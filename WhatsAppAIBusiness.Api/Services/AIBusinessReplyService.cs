using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class AIBusinessReplyService : IAIBusinessReplyService
{
    private const int StateMinutes = 15;
    private const string TestChatPrefix = "AI_TEST_CHAT_";
    private const string Fallback = "Sorry 😊 I don't have that information saved right now. Our staff can help you with this.";
    private readonly AppDbContext _dbContext;
    private readonly IMenuOptionService _menuOptionService;
    private readonly IGeminiAIService _geminiAIService;
    private readonly ILogger<AIBusinessReplyService> _logger;

    public AIBusinessReplyService(AppDbContext dbContext, IBookingHandoffService bookingHandoffService, IMenuOptionService menuOptionService, IGeminiAIService geminiAIService, ILogger<AIBusinessReplyService> logger)
    {
        _dbContext = dbContext;
        _menuOptionService = menuOptionService;
        _geminiAIService = geminiAIService;
        _logger = logger;
    }

    public Task<string> GenerateReplyAsync(int tenantId, string customerMessage) => GenerateTenantReplyAsync(tenantId, customerMessage, "UNKNOWN", null);
    public Task<string> GenerateTenantReplyAsync(int tenantId, string messageText) => GenerateTenantReplyAsync(tenantId, messageText, "UNKNOWN", null);
    public Task<string> GenerateTenantReplyAsync(int tenantId, string messageText, string source) => GenerateTenantReplyAsync(tenantId, messageText, source, null);

    public async Task<string> GenerateTenantReplyAsync(int tenantId, string messageText, string source, string? customerPhone)
    {
        var tenant = await _dbContext.Tenants.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId);
        var profile = await _dbContext.TenantBusinessProfiles.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId);
        _logger.LogInformation("Business profile loaded for AI reply. tenantId={TenantId} profileLoaded={ProfileLoaded} isProfileCompleted={IsProfileCompleted}", tenantId, profile is not null, profile?.IsProfileCompleted ?? false);
        var businessName = TrimOrNull(profile?.BusinessDisplayName) ?? (string.IsNullOrWhiteSpace(tenant?.BusinessName) ? "our business" : tenant.BusinessName.Trim());
        var businessType = string.IsNullOrWhiteSpace(tenant?.BusinessType) ? "Custom" : tenant.BusinessType.Trim();
        var industry = IndustryFlowDefaults.GetBusinessCategory(businessType);
        var category = industry.ToLowerInvariant();
        var isRetail = industry.Equals("Retail", StringComparison.OrdinalIgnoreCase);
        var customerKey = string.IsNullOrWhiteSpace(customerPhone) ? (source.Equals("AI_TEST_CHAT", StringComparison.OrdinalIgnoreCase) ? $"{TestChatPrefix}{tenantId}" : "UNKNOWN") : customerPhone.Trim();
        var normalized = Normalize(messageText);
        var menus = await _menuOptionService.GetOrCreateEnabledOptionsAsync(tenantId);
        var actions = await LoadActionsAsync(tenantId);
        var staffAction = actions.FirstOrDefault(IsContactStaffAction);

        if (IsReset(normalized))
        {
            await ClearStateAsync(tenantId, customerKey, "reset");
            Log(source, tenantId, customerKey, messageText, normalized, null, null, null, "RESET", "cleared");
            return "Okay 😊 I've reset the chat. Please type 'menu' to see options again.";
        }

        if (IsGreeting(normalized))
        {
            await ClearStateAsync(tenantId, customerKey, "menu");
            var reply = BuildMenu(businessName, menus, profile?.ShortDescription);
            Log(source, tenantId, customerKey, messageText, normalized, null, null, null, "MENU_OPTION", "cleared");
            return reply;
        }

        var menu = MatchMenu(menus, normalized);
        if (menu is not null)
        {
            var intent = IntentForMenu(menu, businessType);
            var reply = BuildMenuReply(menu, staffAction, businessType);
            var template = await LoadIndustryTemplateAsync(industry, menu.OptionNumber);
            var firstStep = FirstInputStep(template);
            if (template is not null && firstStep is not null)
            {
                var customization = await LoadCustomizationAsync(tenantId, industry, menu.OptionNumber, template.FlowKey);
                var question = TrimOrNull(customization?.CustomBotQuestion) ?? BuildStepQuestion(template, firstStep, new Dictionary<string, string>());
                reply = AppendOnce(reply, question, DuplicateHint(menu.OptionNumber));
                await SaveIndustryStateAsync(tenantId, customerKey, intent, menu.OptionNumber, menu.OptionTitle, template.FlowKey, firstStep.StepKey, messageText, reply);
                Log(source, tenantId, customerKey, messageText, normalized, menu.OptionNumber, menu.OptionTitle, intent, "INDUSTRY_FLOW_START", "updated");
                return reply;
            }

            await SaveStateAsync(tenantId, customerKey, intent, menu.OptionNumber, menu.OptionTitle, messageText, reply);
            Log(source, tenantId, customerKey, messageText, normalized, menu.OptionNumber, menu.OptionTitle, intent, "MENU_OPTION", "updated");
            return reply;
        }

        var activeIndustryState = await ActiveStateAsync(tenantId, customerKey);
        if (activeIndustryState is not null && !string.IsNullOrWhiteSpace(activeIndustryState.CurrentFlowKey))
        {
            var industryReply = await ContinueIndustryFlowAsync(activeIndustryState, messageText, industry, staffAction, profile);
            if (!string.IsNullOrWhiteSpace(industryReply))
            {
                Log(source, tenantId, customerKey, messageText, normalized, activeIndustryState.CurrentOptionNumber ?? activeIndustryState.LastMenuOptionNumber, activeIndustryState.LastMenuOptionTitle, activeIndustryState.CurrentIntent, "INDUSTRY_FLOW", activeIndustryState.IsCompleted ? "completed" : "updated");
                return industryReply;
            }
        }

        var action = MatchAction(actions, normalized);
        if (action is not null)
        {
            var intent = IntentForAction(action, businessType);
            var reply = IsContactStaffAction(action) ? StaffReply(null, action.ActionUrl) : ActionStartReply(action, category);
            await SaveStateAsync(tenantId, customerKey, intent, null, action.Label, messageText, reply);
            Log(source, tenantId, customerKey, messageText, normalized, null, action.Label, intent, "ACTION_HANDOFF", "updated");
            return reply;
        }

        var state = activeIndustryState ?? await ActiveStateAsync(tenantId, customerKey);
        if (state is not null && string.IsNullOrWhiteSpace(state.CurrentFlowKey))
        {
            var contextReply = await ContinueFlowAsync(state, messageText, normalized, category, isRetail, staffAction);
            if (!string.IsNullOrWhiteSpace(contextReply))
            {
                Log(source, tenantId, customerKey, messageText, normalized, state.CurrentOptionNumber ?? state.LastMenuOptionNumber, state.LastMenuOptionTitle, state.CurrentIntent, "CONTEXT_FLOW", state.IsCompleted ? "completed" : "updated");
                return contextReply;
            }
        }

        if (isRetail && IsRetailProduct(normalized))
        {
            var reply = RetailProductReply(messageText);
            await SaveStateAsync(tenantId, customerKey, "ProductInquiry", null, null, messageText, reply);
            Log(source, tenantId, customerKey, messageText, normalized, null, null, "ProductInquiry", "CONTEXT_FOLLOWUP", "updated");
            return reply;
        }

        var profileReply = BusinessProfileAnswer(normalized, profile, staffAction);
        if (!string.IsNullOrWhiteSpace(profileReply))
        {
            Log(source, tenantId, customerKey, messageText, normalized, null, null, state?.CurrentIntent, "BUSINESS_PROFILE", "unchanged");
            return profileReply;
        }

        var answers = await _dbContext.BusinessKnowledgeAnswers.Include(x => x.Question).Where(x => x.TenantId == tenantId && !string.IsNullOrWhiteSpace(x.AnswerText)).ToListAsync();
        var direct = DirectAnswer(messageText, answers);
        if (!string.IsNullOrWhiteSpace(direct))
        {
            Log(source, tenantId, customerKey, messageText, normalized, null, null, state?.CurrentIntent, "AI_TRAINING", "unchanged");
            return $"😊 Sure! Here is the information:\n\n{direct}";
        }

        var aiSetting = await _dbContext.AISettings.FirstOrDefaultAsync(x => x.TenantId == tenantId) ?? new AISetting();
        try
        {
            var ai = await _geminiAIService.AskAsync(messageText, answers, aiSetting);
            if (string.IsNullOrWhiteSpace(ai) || GeminiFailed(ai) || Unknown(ai, aiSetting))
            {
                Log(source, tenantId, customerKey, messageText, normalized, null, null, state?.CurrentIntent, "FALLBACK", "unchanged");
                return Fallback;
            }

            Log(source, tenantId, customerKey, messageText, normalized, null, null, state?.CurrentIntent, "GEMINI", "unchanged");
            return ai.Trim();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gemini fallback failed. tenantId={TenantId} source={Source}", tenantId, source);
            Log(source, tenantId, customerKey, messageText, normalized, null, null, state?.CurrentIntent, "FALLBACK", "unchanged");
            return Fallback;
        }
    }

    private async Task<List<ActionRoute>> LoadActionsAsync(int tenantId)
    {
        var actions = await _dbContext.ActionHandoffs.AsNoTracking().Where(x => x.TenantId == tenantId && x.IsEnabled).OrderBy(x => x.ActionHandoffId).Select(x => new ActionRoute(x.ActionType, x.Label, x.ServiceName, x.ActionUrl, x.TriggerKeywords)).ToListAsync();
        if (actions.Count > 0) return actions;
        var legacy = await _dbContext.TenantBookingHandoffSettings.AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IsEnabled);
        if (legacy is not null) actions.Add(new ActionRoute("Booking", "Booking Support", string.IsNullOrWhiteSpace(legacy.ServiceName) ? "Booking Support" : legacy.ServiceName, legacy.BookingUrl, "book,booking,reserve,slot,appointment,schedule"));
        return actions;
    }


    private static string StartStep(string intent, int? optionNo)
    {
        return optionNo switch
        {
            1 when intent.StartsWith("Retail") => "AskProduct",
            1 when intent == "SalonServiceFlow" => "AskService",
            1 when intent == "RestaurantServiceFlow" => "AskFoodItem",
            1 when intent == "PlayzoneServiceFlow" => "AskBookingDetails",
            1 when intent == "HotelServiceFlow" => "AskRoomDetails",
            1 when intent == "TuitionServiceFlow" => "AskSubjectGrade",
            1 when intent == "HealthcareServiceFlow" => "AskAppointmentDetails",
            1 => "AskRequirement",
            2 when intent.StartsWith("Retail") => "AskProduct",
            2 => "AskPriceDetails",
            3 => "AskTimingType",
            4 => "AskLocationHelp",
            5 => "AskHelpReason",
            _ => "AskDetails"
        };
    }

    private static string StartFollowUp(int optionNo, string category, bool retail)
    {
        return optionNo switch
        {
            1 when retail => "What product are you looking for? You can reply with a product name or model. 😊",
            1 => category switch
            {
                "salon" => "What service do you need? Example: haircut, facial, hair color, makeup. ✂️",
                "restaurant" => "What food item are you looking for? 🍽️",
                "playzone" => "Please share the date, time, and number of kids. 🎈",
                "hotel" => "What type of room are you looking for? Please share check-in date, nights, and guests. 🏨",
                "tuition" => "What subject and grade/class are you looking for? 🎓",
                "healthcare" => "What service or appointment do you need? Please share preferred date/time. 🏥",
                _ => "What service do you need? 😊"
            },
            2 when retail => "Please tell us the product name or model, and our staff will confirm the latest price. 😊",
            2 => category switch
            {
                "salon" => "Which service price do you want to know? Example: haircut, facial, hair color. 💇",
                "restaurant" => "Which menu item price do you want to know? 🍽️",
                "playzone" => "Which package price do you want to know? Example: hourly play, birthday package, group package. 🎈",
                "hotel" => "Which room type or date price do you want to know? 🏨",
                "tuition" => "Which subject/class fee do you want to know? 🎓",
                "healthcare" => "Which service or consultation fee do you want to know? 🏥",
                _ => "What price details do you need? 😊"
            },
            3 => "Do you want to know today's timing, weekend timing, or holiday timing? 😊",
            4 => "Do you need directions, map link, or delivery/service area details? 📍",
            5 => "Please tell us what you need help with. 😊",
            _ => string.Empty
        };
    }

    private static string DuplicateHint(int optionNo)
    {
        return optionNo switch
        {
            1 => "what",
            2 => "price",
            3 => "timing",
            4 => "directions",
            5 => "help",
            _ => string.Empty
        };
    }

    private static string AppendOnce(string reply, string followUp, string duplicateHint)
    {
        if (string.IsNullOrWhiteSpace(followUp)) return reply;
        if (!string.IsNullOrWhiteSpace(duplicateHint) && reply.Contains(duplicateHint, StringComparison.OrdinalIgnoreCase)) return reply;
        return $"{reply}\n\n{followUp}";
    }
    private async Task<CustomerConversationState?> ActiveStateAsync(int tenantId, string key)
    {
        var state = await _dbContext.CustomerConversationStates.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerPhone == key);
        if (state is null) return null;
        if (state.ExpiresAt > DateTime.UtcNow) return state;
        _dbContext.CustomerConversationStates.Remove(state);
        await _dbContext.SaveChangesAsync();
        return null;
    }

    private async Task SaveStateAsync(int tenantId, string key, string intent, int? optionNo, string? optionTitle, string user, string bot)
    {
        var state = await _dbContext.CustomerConversationStates.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerPhone == key);
        if (state is null)
        {
            state = new CustomerConversationState { TenantId = tenantId, CustomerPhone = key, CreatedAt = DateTime.UtcNow };
            _dbContext.CustomerConversationStates.Add(state);
        }
        state.CurrentIntent = intent;
        state.CurrentOptionNumber = optionNo;
        state.CurrentFlowKey = null;
        state.CurrentStep = StartStep(intent, optionNo);
        state.LastMenuOptionNumber = optionNo;
        state.LastMenuOptionTitle = optionTitle;
        state.LastUserMessage = user;
        state.LastBotReply = bot;
        state.CollectedDataJson = "{}";
        state.IsCompleted = false;
        state.ExpiresAt = DateTime.UtcNow.AddMinutes(StateMinutes);
        state.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
    }


    private async Task SaveIndustryStateAsync(int tenantId, string key, string intent, int optionNo, string? optionTitle, string flowKey, string stepKey, string user, string bot)
    {
        var state = await _dbContext.CustomerConversationStates.FirstOrDefaultAsync(x => x.TenantId == tenantId && x.CustomerPhone == key);
        if (state is null)
        {
            state = new CustomerConversationState { TenantId = tenantId, CustomerPhone = key, CreatedAt = DateTime.UtcNow };
            _dbContext.CustomerConversationStates.Add(state);
        }

        state.CurrentIntent = intent;
        state.CurrentOptionNumber = optionNo;
        state.CurrentFlowKey = flowKey;
        state.CurrentStep = stepKey;
        state.LastMenuOptionNumber = optionNo;
        state.LastMenuOptionTitle = optionTitle;
        state.LastUserMessage = user;
        state.LastBotReply = bot;
        state.CollectedDataJson = "{}";
        state.IsCompleted = false;
        state.ExpiresAt = DateTime.UtcNow.AddMinutes(StateMinutes);
        state.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
    }

    private async Task<IndustryFlowTemplateDefinition?> LoadIndustryTemplateAsync(string industry, int optionNumber)
    {
        var dbTemplate = await _dbContext.IndustryFlowTemplates.AsNoTracking()
            .Include(x => x.Steps.Where(s => s.IsActive))
            .Where(x => x.IsActive && x.Industry == industry && x.OptionNumber == optionNumber)
            .OrderBy(x => x.TemplateId)
            .FirstOrDefaultAsync();

        if (dbTemplate is not null)
        {
            return new IndustryFlowTemplateDefinition(
                dbTemplate.Industry,
                dbTemplate.OptionNumber,
                dbTemplate.FlowKey,
                dbTemplate.FlowTitle,
                dbTemplate.Description,
                dbTemplate.Steps
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.StepOrder)
                    .Select(x => new IndustryFlowStepDefinition(x.StepKey, x.StepOrder, x.BotQuestionTemplate, x.ExpectedInputType, x.SaveAsField, x.NextStepKey, x.IsCompletionStep))
                    .ToList());
        }

        return IndustryFlowDefaults.GetTemplate(industry, optionNumber);
    }

    private async Task<TenantFlowCustomization?> LoadCustomizationAsync(int tenantId, string industry, int optionNumber, string flowKey)
    {
        return await _dbContext.TenantFlowCustomizations.AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.IsActive && x.Industry == industry && x.OptionNumber == optionNumber && x.FlowKey == flowKey);
    }

    private async Task<string?> ContinueIndustryFlowAsync(CustomerConversationState state, string messageText, string industry, ActionRoute? staffAction, TenantBusinessProfile? profile)
    {
        if (state.IsCompleted)
        {
            return "Would you like to start a new request? Type 'menu' to see options. 😊";
        }

        if (state.CurrentOptionNumber is null || string.IsNullOrWhiteSpace(state.CurrentFlowKey))
        {
            return null;
        }

        var template = await LoadIndustryTemplateAsync(industry, state.CurrentOptionNumber.Value);
        if (template is null || !template.FlowKey.Equals(state.CurrentFlowKey, StringComparison.OrdinalIgnoreCase))
        {
            template = IndustryFlowDefaults.All.FirstOrDefault(x => x.FlowKey.Equals(state.CurrentFlowKey, StringComparison.OrdinalIgnoreCase));
        }

        if (template is null)
        {
            return null;
        }

        var currentStep = template.Steps.FirstOrDefault(x => x.StepKey.Equals(state.CurrentStep, StringComparison.OrdinalIgnoreCase)) ?? FirstInputStep(template);
        if (currentStep is null)
        {
            return null;
        }

        var data = ReadData(state.CollectedDataJson);
        var intent = DetectCustomerIntent(messageText, state);

        if (state.CurrentStep == "AskStaffConfirm")
        {
            if (intent.NoClose)
            {
                state.IsCompleted = true;
                state.CurrentStep = "Completed";
                var closeReply = "You're welcome 😊 Type 'menu' if you need anything else.";
                await TouchStateAsync(state, messageText, closeReply);
                return closeReply;
            }

            if (intent.Yes || intent.HumanSupport)
            {
                state.IsCompleted = true;
                state.CurrentStep = "Completed";
                var handoffReply = BuildStaffHandoffReply(data, staffAction, profile);
                state.CollectedDataJson = WriteData(data);
                await TouchStateAsync(state, messageText, handoffReply);
                return handoffReply;
            }
        }

        if (intent.HumanSupport && state.CurrentOptionNumber != 5)
        {
            SaveCurrentStepData(template, currentStep, data, messageText);
            ExtractExtraDetails(template, data, messageText);
            state.IsCompleted = true;
            state.CurrentStep = "Completed";
            var handoffReply = BuildStaffHandoffReply(data, staffAction, profile);
            state.CollectedDataJson = WriteData(data);
            await TouchStateAsync(state, messageText, handoffReply);
            return handoffReply;
        }

        var profileIntentReply = BuildProfileIntentReply(intent, profile, template, data);
        if (!string.IsNullOrWhiteSpace(profileIntentReply) && !intent.Delivery && !intent.Pickup)
        {
            await TouchStateAsync(state, messageText, profileIntentReply);
            return profileIntentReply;
        }

        if ((intent.Delivery || intent.Pickup) && IsDeliveryPickupIrrelevant(template.Industry))
        {
            var redirect = DeliveryPickupRedirect(template.Industry);
            await TouchStateAsync(state, messageText, redirect);
            return redirect;
        }

        SaveCurrentStepData(template, currentStep, data, messageText);
        ExtractExtraDetails(template, data, messageText);

        if (IsDeliveryPickupIndustry(template.Industry) && IsPickup(data))
        {
            state.CurrentStep = "AskStaffConfirm";
            var pickupReply = BuildPickupReply(template.Industry, profile);
            state.CollectedDataJson = WriteData(data);
            await TouchStateAsync(state, messageText, pickupReply);
            return pickupReply;
        }

        if (IsDeliveryPickupIndustry(template.Industry) && IsDelivery(data) && !HasArea(data))
        {
            state.CurrentStep = "AskArea";
            var askArea = "Sure 🚚 Please share your delivery area or location.";
            state.CollectedDataJson = WriteData(data);
            await TouchStateAsync(state, messageText, askArea);
            return askArea;
        }

        if (IsDeliveryPickupIndustry(template.Industry) && IsDelivery(data) && HasArea(data) && !HasContact(data))
        {
            state.CurrentStep = "AskContact";
            var areaReply = $"Thanks ✅ I noted your delivery area:\n\n📍 Area: {GetArea(data)}\n\nOur staff will confirm delivery availability, fee, and final details. 😊\n\nWould you like to share your contact number for faster support?";
            state.CollectedDataJson = WriteData(data);
            await TouchStateAsync(state, messageText, areaReply);
            return areaReply;
        }

        var nextStep = NextStep(template, currentStep, data);
        string reply;
        if (nextStep is null || nextStep.IsCompletionStep)
        {
            var customization = await LoadCustomizationAsync(state.TenantId, template.Industry, template.OptionNumber, template.FlowKey);
            reply = BuildIndustrySummary(template, data, customization, staffAction);
            state.IsCompleted = true;
            state.CurrentStep = "Completed";
        }
        else
        {
            reply = BuildStepQuestion(template, nextStep, data);
            state.CurrentStep = nextStep.StepKey;
        }

        state.CollectedDataJson = WriteData(data);
        await TouchStateAsync(state, messageText, reply);
        return reply;
    }

    private static IndustryFlowStepDefinition? FirstInputStep(IndustryFlowTemplateDefinition? template)
    {
        return template?.Steps.Where(x => !x.IsCompletionStep).OrderBy(x => x.StepOrder).FirstOrDefault();
    }

    private static IndustryFlowStepDefinition? NextStep(IndustryFlowTemplateDefinition template, IndustryFlowStepDefinition currentStep, Dictionary<string, string> data)
    {
        IndustryFlowStepDefinition? next = null;
        if (!string.IsNullOrWhiteSpace(currentStep.NextStepKey))
        {
            next = template.Steps.FirstOrDefault(x => x.StepKey.Equals(currentStep.NextStepKey, StringComparison.OrdinalIgnoreCase));
        }

        next ??= template.Steps.Where(x => x.StepOrder > currentStep.StepOrder).OrderBy(x => x.StepOrder).FirstOrDefault();

        while (next is not null && !next.IsCompletionStep && !string.IsNullOrWhiteSpace(next.SaveAsField) && data.ContainsKey(next.SaveAsField))
        {
            next = string.IsNullOrWhiteSpace(next.NextStepKey)
                ? template.Steps.Where(x => x.StepOrder > next.StepOrder).OrderBy(x => x.StepOrder).FirstOrDefault()
                : template.Steps.FirstOrDefault(x => x.StepKey.Equals(next.NextStepKey, StringComparison.OrdinalIgnoreCase));
        }

        return next;
    }

    private static void SaveCurrentStepData(IndustryFlowTemplateDefinition template, IndustryFlowStepDefinition step, Dictionary<string, string> data, string messageText)
    {
        if (string.IsNullOrWhiteSpace(step.SaveAsField)) return;
        var clean = Clean(messageText);
        if (template.Industry.Equals("Retail", StringComparison.OrdinalIgnoreCase) && step.SaveAsField == "category")
        {
            data[step.SaveAsField] = IndustryFlowDefaults.DetectRetailCategory(clean);
            data["originalRequest"] = clean;
            return;
        }

        if (step.SaveAsField.Contains("contact", StringComparison.OrdinalIgnoreCase))
        {
            data[step.SaveAsField] = ExtractPhone(clean) ?? clean;
            return;
        }

        if (step.SaveAsField.Equals("deliveryType", StringComparison.OrdinalIgnoreCase))
        {
            data[step.SaveAsField] = DetectDeliveryType(clean) ?? clean;
            return;
        }

        data[step.SaveAsField] = clean;
    }

    private static void ExtractExtraDetails(IndustryFlowTemplateDefinition template, Dictionary<string, string> data, string messageText)
    {
        var clean = Clean(messageText);
        var normalized = Normalize(clean);
        var deliveryType = DetectDeliveryType(clean);
        if (!string.IsNullOrWhiteSpace(deliveryType) && !data.ContainsKey("deliveryType")) data["deliveryType"] = deliveryType;
        var phone = ExtractPhone(clean);
        if (!string.IsNullOrWhiteSpace(phone) && !data.ContainsKey("contactNumber")) data["contactNumber"] = phone;
        var area = ExtractArea(clean);
        if (!string.IsNullOrWhiteSpace(area) && !data.ContainsKey("area")) data["area"] = area;

        if (template.Industry.Equals("Retail", StringComparison.OrdinalIgnoreCase))
        {
            if (!data.ContainsKey("details") && (normalized.Contains("gb") || normalized.Contains("pink") || normalized.Contains("black") || normalized.Contains("white") || normalized.Contains("fast charger") || normalized.Contains("type c"))) data["details"] = RemoveKnownTokens(clean);
            if (!data.ContainsKey("category")) data["category"] = IndustryFlowDefaults.DetectRetailCategory(clean);
        }

        if (template.Industry.Equals("Restaurant", StringComparison.OrdinalIgnoreCase))
        {
            var quantity = ExtractQuantity(clean);
            if (!string.IsNullOrWhiteSpace(quantity) && !data.ContainsKey("quantity")) data["quantity"] = quantity;
            if (!data.ContainsKey("item")) data["item"] = RemoveKnownTokens(clean);
        }

        if (template.Industry.Equals("Salon", StringComparison.OrdinalIgnoreCase))
        {
            if (!data.ContainsKey("service") && AnyWord(normalized, "haircut", "facial", "makeup", "color", "hair", "spa")) data["service"] = ExtractKnownPhrase(clean, "haircut", "facial", "makeup", "hair color", "color", "spa") ?? clean;
            if (!data.ContainsKey("dateTime"))
            {
                var dateTime = ExtractDateTimePhrase(clean);
                if (!string.IsNullOrWhiteSpace(dateTime)) data["dateTime"] = dateTime;
            }
        }

        if (template.Industry.Equals("Hotel", StringComparison.OrdinalIgnoreCase))
        {
            if (!data.ContainsKey("stayDetails") && (AnyWord(normalized, "friday", "tomorrow", "today", "night", "nights", "guest", "guests") || Regex.IsMatch(normalized, @"\b\d+\s*(night|nights|guest|guests)\b"))) data["stayDetails"] = clean;
        }

        if (template.Industry.Equals("Tuition", StringComparison.OrdinalIgnoreCase))
        {
            if (!data.ContainsKey("subject") && AnyWord(normalized, "maths", "math", "science", "english", "tamil", "ict", "physics", "chemistry", "biology")) data["subject"] = ExtractKnownPhrase(clean, "maths", "math", "science", "english", "tamil", "ict", "physics", "chemistry", "biology") ?? clean;
            if (!data.ContainsKey("gradeClass"))
            {
                var grade = Regex.Match(clean, @"(?i)grade\s*\d+|class\s*\d+");
                if (grade.Success) data["gradeClass"] = grade.Value;
            }
            if (!data.ContainsKey("classMode") && AnyWord(normalized, "online", "physical")) data["classMode"] = normalized.Contains("online") ? "Online" : "Physical";
        }

        if (template.Industry.Equals("Playzone", StringComparison.OrdinalIgnoreCase))
        {
            if (!data.ContainsKey("kidsCount"))
            {
                var kids = Regex.Match(clean, @"(?i)\b\d+\s*(kid|kids|child|children)\b");
                if (kids.Success) data["kidsCount"] = kids.Value;
            }
            if (!data.ContainsKey("packageType") && AnyWord(normalized, "birthday", "hourly", "group", "package")) data["packageType"] = ExtractKnownPhrase(clean, "birthday package", "birthday", "hourly", "group package", "group") ?? clean;
            if (!data.ContainsKey("dateTime"))
            {
                var dateTime = ExtractDateTimePhrase(clean);
                if (!string.IsNullOrWhiteSpace(dateTime)) data["dateTime"] = dateTime;
            }
        }

        if (template.Industry.Equals("Healthcare", StringComparison.OrdinalIgnoreCase) && AnyWord(normalized, "emergency", "urgent", "serious", "chest pain", "bleeding"))
        {
            data["urgentNote"] = "Customer mentioned urgent/emergency words.";
        }
    }


    private static CustomerIntent DetectCustomerIntent(string message, CustomerConversationState state)
    {
        var normalized = Normalize(message);
        var hasPhone = ExtractPhone(message) is not null;
        var area = ExtractArea(message);
        return new CustomerIntent(
            Yes: AnyWord(normalized, "yes", "ok", "okay", "sure", "please", "proceed", "confirm", "venum", "bro") || normalized.Contains("yes please"),
            NoClose: AnyWord(normalized, "no", "thanks", "thank", "later", "vendam", "illa") || normalized.Contains("no thanks"),
            Delivery: AnyWord(normalized, "delivery", "deliver", "send", "courier") || normalized.Contains("home delivery") || normalized.Contains("delivery venum"),
            Pickup: AnyWord(normalized, "pickup", "collect") || normalized.Contains("shop pickup") || normalized.Contains("store pickup") || normalized.Contains("naan varan") || normalized.Contains("shop la"),
            LocationArea: !string.IsNullOrWhiteSpace(area) || AnyWord(normalized, "town", "area", "near", "location"),
            ContactNumber: hasPhone,
            Price: AnyWord(normalized, "price", "cost", "rate", "fees", "package", "evlo", "evvalavu") || normalized.Contains("how much"),
            Stock: AnyWord(normalized, "available", "stock", "iruka", "irukuma", "have") || normalized.Contains("available ah"),
            Warranty: AnyWord(normalized, "warranty", "guarantee", "replace", "return"),
            Payment: AnyWord(normalized, "cash", "card", "pay", "payment") || normalized.Contains("bank transfer") || normalized.Contains("online payment"),
            OpeningTime: AnyWord(normalized, "today", "now", "weekend", "sunday", "holiday") || normalized.Contains("open now") || normalized.Contains("close time"),
            Direction: AnyWord(normalized, "map", "direction", "route", "location", "address") || normalized.Contains("google map"),
            HumanSupport: AnyWord(normalized, "staff", "human", "agent", "manager", "call", "support", "help"));
    }

    private static string? BuildProfileIntentReply(CustomerIntent intent, TenantBusinessProfile? profile, IndustryFlowTemplateDefinition template, Dictionary<string, string> data)
    {
        if (intent.Payment && Has(profile?.PaymentMethods)) return $"💳 Payment methods:\n\n{profile!.PaymentMethods!.Trim()}";
        if (intent.Warranty && Has(profile?.WarrantyInfo)) return $"🛡️ Warranty information:\n\n{profile!.WarrantyInfo!.Trim()}";
        if (intent.Direction && (Has(profile?.Location) || Has(profile?.Address) || Has(profile?.GoogleMapUrl))) return BuildLocationReply(profile!, template.Industry);
        if (intent.OpeningTime && Has(profile?.OpeningHours)) return $"⏰ Opening hours:\n\n{profile!.OpeningHours!.Trim()}";
        if (intent.Delivery && Has(profile?.DeliveryInfo)) return $"🛵 Delivery information:\n\n{profile!.DeliveryInfo!.Trim()}\n\nPlease share your delivery area or location.";
        if (intent.Stock && template.Industry == "Retail") return $"Stock can change quickly. Our staff will confirm current availability for {GetData(data, "category")}. 😊";
        if (intent.Price && template.Industry == "Retail") return "Price can change based on storage, color, and current stock. Our staff will confirm latest price. 💰";
        return null;
    }

    private static bool IsDeliveryPickupIndustry(string industry) => industry is "Retail" or "Restaurant" or "Custom";
    private static bool IsDeliveryPickupIrrelevant(string industry) => industry is "Salon" or "Hotel" or "Tuition" or "Playzone" or "Healthcare";
    private static bool IsDelivery(Dictionary<string, string> data) => data.TryGetValue("deliveryType", out var value) && value.Equals("Delivery", StringComparison.OrdinalIgnoreCase);
    private static bool IsPickup(Dictionary<string, string> data) => data.TryGetValue("deliveryType", out var value) && value.Equals("Pickup", StringComparison.OrdinalIgnoreCase);
    private static bool HasArea(Dictionary<string, string> data) => data.ContainsKey("area") || data.ContainsKey("deliveryArea");
    private static bool HasContact(Dictionary<string, string> data) => data.ContainsKey("contactNumber") || data.ContainsKey("patientContact");
    private static string GetArea(Dictionary<string, string> data) => data.TryGetValue("deliveryArea", out var deliveryArea) ? deliveryArea : GetData(data, "area");

    private static string DeliveryPickupRedirect(string industry) => industry switch
    {
        "Salon" => "You can visit the salon at our location. Please share the service and preferred date/time. ✂️",
        "Hotel" => "For hotel bookings, please share check-in date, number of nights, and guests. 🏨",
        "Tuition" => "For classes, please share subject, grade/class, and online or physical preference. 🎓",
        "Playzone" => "Playzone booking is for visiting our location. Please share date, time, and number of kids. 🎈",
        "Healthcare" => "For appointments, please share the service/doctor needed, preferred time, and contact number. 🏥",
        _ => "Sure 😊 Could you share a little more detail about what you need?"
    };

    private static string BuildPickupReply(string industry, TenantBusinessProfile? profile)
    {
        var location = TrimOrNull(profile?.Location) ?? TrimOrNull(profile?.Address) ?? "Please contact staff for the exact location.";
        var hours = TrimOrNull(profile?.OpeningHours) ?? "Please contact staff for today's latest opening hours.";
        var label = industry == "Restaurant" ? "Restaurant Location" : "Shop Location";
        var reply = $"Okay ✅ {(industry == "Restaurant" ? "Pickup" : "Store pickup")} noted.\n\n📍 {label}:\n{location}\n\n⏰ Opening Hours:\n{hours}\n\nOur staff will confirm availability before you visit. 😊";
        if (Has(profile?.GoogleMapUrl)) reply += $"\n\n🗺️ Map:\n{profile!.GoogleMapUrl!.Trim()}";
        return reply + "\n\nWould you like staff to confirm before you come?";
    }

    private static string BuildLocationReply(TenantBusinessProfile profile, string industry)
    {
        var label = industry switch { "Restaurant" => "Restaurant Location", "Hotel" => "Hotel Location", "Playzone" => "Playzone Location", "Salon" => "Salon Location", _ => "Location" };
        var parts = new List<string>();
        if (Has(profile.Location)) parts.Add($"📍 {label}:\n{profile.Location!.Trim()}");
        if (Has(profile.Address) && !string.Equals(profile.Address!.Trim(), profile.Location?.Trim(), StringComparison.OrdinalIgnoreCase)) parts.Add($"Address:\n{profile.Address.Trim()}");
        if (Has(profile.GoogleMapUrl)) parts.Add($"🗺️ Map:\n{profile.GoogleMapUrl!.Trim()}");
        return parts.Count == 0 ? "Please contact staff for the exact location. 😊" : string.Join("\n\n", parts);
    }

    private static string BuildStaffHandoffReply(Dictionary<string, string> data, ActionRoute? staffAction, TenantBusinessProfile? profile)
    {
        var url = TrimOrNull(staffAction?.ActionUrl) ?? TrimOrNull(profile?.StaffContactUrl);
        var reply = $"Sure 👩‍💼 Our staff can help you.\n\nI've noted your request:\n{BuildDataSummary(data)}";
        if (!string.IsNullOrWhiteSpace(url)) reply += $"\n\nYou can also contact staff here:\n🔗 {url}";
        return reply + "\n\nThank you 😊";
    }

    private static string? ExtractArea(string value)
    {
        var normalized = Normalize(value);
        var known = new[] { "jaffna", "colombo", "trinco", "trincomalee", "kandy", "galle", "town", "nallur", "kokuvil", "chunnakam", "point pedro", "vavuniya", "batticaloa", "negombo" };
        var found = known.FirstOrDefault(x => normalized.Contains(x));
        if (!string.IsNullOrWhiteSpace(found)) return CultureTitle(found);
        var match = Regex.Match(value, @"(?i)(?:area|location|near)\s+([\p{L}\s]{3,40})");
        return match.Success ? Clean(match.Groups[1].Value) : null;
    }

    private static string? ExtractQuantity(string value)
    {
        var match = Regex.Match(value, @"\b\d+\b");
        return match.Success ? match.Value : null;
    }

    private static string? ExtractKnownPhrase(string value, params string[] phrases)
    {
        var normalized = Normalize(value);
        var phrase = phrases.FirstOrDefault(x => normalized.Contains(Normalize(x)));
        return string.IsNullOrWhiteSpace(phrase) ? null : phrase;
    }

    private static string? ExtractDateTimePhrase(string value)
    {
        var match = Regex.Match(value, @"(?i)(today|tomorrow|monday|tuesday|wednesday|thursday|friday|saturday|sunday).*$|\b\d{1,2}\s*(am|pm)\b.*$");
        return match.Success ? Clean(match.Value) : null;
    }

    private static string RemoveKnownTokens(string value)
    {
        var clean = Regex.Replace(value, @"(?i)\b(delivery|deliver|pickup|collect|jaffna|colombo|trinco|trincomalee|kandy|galle|town)\b", " ");
        clean = Regex.Replace(clean, @"(?:\+?94|0)?\d{9,10}", " ");
        return Clean(clean);
    }

    private static string CultureTitle(string value) => string.Join(" ", value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => char.ToUpperInvariant(x[0]) + x[1..].ToLowerInvariant()));
    private static string BuildStepQuestion(IndustryFlowTemplateDefinition template, IndustryFlowStepDefinition step, Dictionary<string, string> data)
    {
        if (template.Industry.Equals("Retail", StringComparison.OrdinalIgnoreCase) && step.StepKey == "AskProductDetails")
        {
            return IndustryFlowDefaults.RetailDetailsQuestion(GetData(data, "category"));
        }

        return RenderTemplate(step.BotQuestionTemplate, data);
    }

    private static string BuildIndustrySummary(IndustryFlowTemplateDefinition template, Dictionary<string, string> data, TenantFlowCustomization? customization, ActionRoute? staffAction)
    {
        var custom = TrimOrNull(customization?.CustomFinalMessage);
        if (!string.IsNullOrWhiteSpace(custom))
        {
            return RenderTemplate(custom, data);
        }

        var summary = BuildDataSummary(data);
        var supportLink = string.IsNullOrWhiteSpace(staffAction?.ActionUrl) ? string.Empty : $"\n\nStaff link:\n🔗 {staffAction.ActionUrl.Trim()}";

        if (template.OptionNumber == 2)
        {
            return $"Great 💰 I noted your price/fee request:\n\n{summary}\n\nOur staff will confirm the latest price, availability, and details. 😊{supportLink}";
        }

        if (template.OptionNumber == 3)
        {
            return $"Thanks ⏰ I noted your timing question:\n\n{summary}\n\nOur staff will confirm the latest schedule if anything has changed. 😊";
        }

        if (template.OptionNumber == 4)
        {
            return $"Thanks 📍 I noted your location/direction request:\n\n{summary}\n\nOur staff can confirm the exact map, directions, or service area. 😊{supportLink}";
        }

        if (template.OptionNumber == 5)
        {
            return $"Thank you 👩‍💼 I noted your staff support request:\n\n{summary}\n\nOur staff will help you with the next step. 😊{supportLink}";
        }

        return template.Industry switch
        {
            "Retail" => $"Great ✅ I noted your retail request:\n\n{summary}\n\nStock, price, warranty, and repair cost can change. Our staff will confirm the latest details. 😊{supportLink}",
            "Salon" => $"Great ✂️ I noted your appointment request:\n\n{summary}\n\nOur staff will confirm the available slot, service details, and price. 😊",
            "Restaurant" => $"Great 🍽️ I noted your order request:\n\n{summary}\n\nOur staff will confirm availability, total price, and delivery time. 😊",
            "Hotel" => $"Great 🏨 I noted your room reservation request:\n\n{summary}\n\nOur staff will confirm room availability, price, and booking details. 😊",
            "Tuition" => $"Great 🎓 I noted your class inquiry:\n\n{summary}\n\nOur staff will confirm subject availability, class time, and fees. 😊",
            "Playzone" => $"Great 🎈 I noted your playzone booking request:\n\n{summary}\n\nOur staff will confirm the available slot and package details. 😊",
            "Healthcare" => $"Thank you 🏥 I noted your appointment request:\n\n{summary}\n\nOur staff will confirm the available time and next steps. Please contact clinic staff or emergency service immediately for urgent emergencies. 😊",
            _ => $"Sure 😊 I noted your request:\n\n{summary}\n\nOur staff can help you with the next step."
        };
    }

    private static string BuildDataSummary(Dictionary<string, string> data)
    {
        var lines = data
            .Where(x => !string.IsNullOrWhiteSpace(x.Value) && x.Key != "urgentNote")
            .Select(x => $"• {HumanizeField(x.Key)}: {x.Value.Trim()}")
            .ToList();

        return lines.Count == 0 ? "• Details: Customer request" : string.Join("\n", lines);
    }

    private static string RenderTemplate(string template, Dictionary<string, string> data)
    {
        var result = template.Replace("{summary}", BuildDataSummary(data), StringComparison.OrdinalIgnoreCase);
        foreach (var item in data)
        {
            result = result.Replace("{" + item.Key + "}", item.Value, StringComparison.OrdinalIgnoreCase);
        }

        return result;
    }

    private static string HumanizeField(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return "Details";
        var text = Regex.Replace(key, "([a-z])([A-Z])", "$1 $2");
        return char.ToUpperInvariant(text[0]) + text[1..];
    }

    private static string? DetectDeliveryType(string value)
    {
        var normalized = Normalize(value);
        if (AnyWord(normalized, "delivery", "deliver", "send")) return "Delivery";
        if (AnyWord(normalized, "pickup", "pick", "collect", "store")) return "Pickup";
        return null;
    }

    private static string? ExtractPhone(string value)
    {
        var match = Regex.Match(value, @"(?:\+?94|0)?\d{9,10}");
        return match.Success ? match.Value : null;
    }
    private async Task TouchStateAsync(CustomerConversationState state, string user, string bot)
    {
        state.LastUserMessage = user;
        state.LastBotReply = bot;
        state.ExpiresAt = DateTime.UtcNow.AddMinutes(StateMinutes);
        state.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
    }

    private async Task ClearStateAsync(int tenantId, string key, string reason)
    {
        var states = await _dbContext.CustomerConversationStates.Where(x => x.TenantId == tenantId && x.CustomerPhone == key).ToListAsync();
        if (states.Count == 0) return;
        _dbContext.CustomerConversationStates.RemoveRange(states);
        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Conversation state cleared. tenantId={TenantId} customerPhone={CustomerPhone} reason={Reason}", tenantId, key, reason);
    }


    private async Task<string?> ContinueFlowAsync(CustomerConversationState state, string messageText, string normalized, string category, bool isRetail, ActionRoute? staffAction)
    {
        if (state.IsCompleted)
        {
            return "Would you like to start a new request? Type 'menu' to see options. 😊";
        }

        if (IsThanksOrNo(normalized) && state.CurrentStep == "AskStaffConfirm")
        {
            state.IsCompleted = true;
            state.CurrentStep = "Completed";
            var noReply = "Okay 😊 Thank you for contacting us.\n\nIf you need anything else, type 'menu'.";
            await TouchStateAsync(state, messageText, noReply);
            return noReply;
        }

        if (IsYesOrStaff(normalized) && state.CurrentStep == "AskStaffConfirm")
        {
            state.IsCompleted = true;
            state.CurrentStep = "Completed";
            var yesReply = "Great 👩‍💼 Our staff will help you with this request.\n\nPlease share your contact number if needed, or wait for our team to respond.\n\nThank you for contacting us! 😊";
            await TouchStateAsync(state, messageText, yesReply);
            return yesReply;
        }

        var data = ReadData(state.CollectedDataJson);
        var clean = Clean(messageText);
        string reply;

        switch (state.CurrentOptionNumber)
        {
            case 1:
                reply = ContinueServicesFlow(state, data, clean, category, isRetail);
                break;
            case 2:
                reply = ContinuePricesFlow(state, data, clean, category, isRetail);
                break;
            case 3:
                reply = ContinueOpeningFlow(state, normalized);
                break;
            case 4:
                reply = ContinueLocationFlow(state, data, clean, normalized, staffAction);
                break;
            case 5:
                reply = ContinueStaffFlow(state, data, clean, normalized, staffAction);
                break;
            default:
                reply = ContextReply(state.CurrentIntent, messageText, category, isRetail) ?? "Would you like to start a new request? Type 'menu' to see options. 😊";
                state.IsCompleted = true;
                state.CurrentStep = "Completed";
                break;
        }

        state.CollectedDataJson = WriteData(data);
        await TouchStateAsync(state, messageText, reply);
        return reply;
    }

    private static string ContinueServicesFlow(CustomerConversationState state, Dictionary<string, string> data, string clean, string category, bool isRetail)
    {
        if (isRetail)
        {
            if (state.CurrentStep == "AskProduct")
            {
                data["product"] = clean;
                state.CurrentStep = "AskVariant";
                return $"Great 😊 You're looking for {clean}.\n\nPlease share the storage, color, or exact variant you need.\nExample: 128GB Pink";
            }
            if (state.CurrentStep == "AskVariant")
            {
                data["variant"] = clean;
                state.CurrentStep = "AskStaffConfirm";
                return $"Thanks ✅\n\nYou're looking for:\n📱 Product: {GetData(data, "product")}\n🎨 Variant: {clean}\n\nStock, price, and warranty can change depending on availability.\nOur staff can confirm the latest details for you. 👩‍💼\n\nWould you like to contact staff now?";
            }
        }

        if (category == "restaurant" && state.CurrentStep == "AskFoodItem")
        {
            data["item"] = clean;
            state.CurrentStep = "AskQuantityDelivery";
            return "Great 🍽️ How many portions do you need? Also tell delivery or pickup.";
        }
        if (category == "restaurant" && state.CurrentStep == "AskQuantityDelivery")
        {
            data["details"] = clean;
            state.IsCompleted = true; state.CurrentStep = "Completed";
            return $"Great ✅ I noted your food request:\n\n🍽️ Item: {GetData(data, "item")}\n📦 Details: {clean}\n\nOur staff will confirm availability, total price, and delivery time. 😊";
        }
        state.IsCompleted = true;
        state.CurrentStep = "Completed";
        return category switch
        {
            "salon" => SaveAndReply(data, "service", clean, "Great ✂️ When would you like to book? Please share your preferred date and time.", state, "AskDateTime", final: false) ?? string.Empty,
            _ => CompleteServiceByCategory(state, data, clean, category)
        };
    }

    private static string CompleteServiceByCategory(CustomerConversationState state, Dictionary<string, string> data, string clean, string category)
    {
        if (category == "salon" && state.CurrentStep == "AskDateTime")
        {
            data["dateTime"] = clean;
            state.IsCompleted = true; state.CurrentStep = "Completed";
            return $"Great ✅ I noted your salon service request:\n\n💇 Service: {GetData(data, "service")}\n⏰ Time: {clean}\n\nOur staff will confirm the available slot and price. 😊";
        }
        state.IsCompleted = true; state.CurrentStep = "Completed";
        return category switch
        {
            "restaurant" => $"Great 🍽️ I noted your food request:\n\n{clean}\n\nOur staff will confirm availability, total price, and delivery time. 😊",
            "playzone" => $"Great 🎈 I noted your playzone request:\n\n{clean}\n\nOur staff will confirm the slot and package details. 😊",
            "hotel" => $"Great 🏨 I noted your room request:\n\n{clean}\n\nOur staff will confirm availability, price, and booking details. 😊",
            "tuition" => $"Great 🎓 I noted your class inquiry:\n\n{clean}\n\nOur staff will confirm class time, fees, and availability. 😊",
            "healthcare" => $"Thank you 🏥 I noted your appointment request:\n\n{clean}\n\nOur staff will confirm the available time and next steps. 😊",
            _ => $"Sure 😊 I noted your request:\n\n{clean}\n\nOur staff can help you with the next step."
        };
    }

    private static string ContinuePricesFlow(CustomerConversationState state, Dictionary<string, string> data, string clean, string category, bool isRetail)
    {
        if (isRetail)
        {
            if (state.CurrentStep == "AskProduct")
            {
                data["product"] = clean;
                state.CurrentStep = "AskVariant";
                return "Great 😊 Please share the storage, color, or exact variant.\nExample: 128GB Pink";
            }
            if (state.CurrentStep == "AskVariant")
            {
                data["variant"] = clean;
                state.CurrentStep = "AskStaffConfirm";
                return $"💰 Thanks ✅\n\nPrice request:\n📱 Product: {GetData(data, "product")}\n🎨 Variant: {clean}\n\nLatest price can change depending on stock and supplier updates.\nOur staff will confirm the exact price for you. 😊\n\nWould you like to contact staff now?";
            }
        }
        state.IsCompleted = true; state.CurrentStep = "Completed";
        return category switch
        {
            "salon" => $"💰 I noted your price request for {clean}.\n\nPrices can vary based on service type and package.\nOur staff will confirm the latest price. 😊",
            "restaurant" => $"💰 I noted your menu price request:\n\n{clean}\n\nOur staff will confirm the latest price and availability. 😊",
            "playzone" => $"💰 I noted your package price request:\n\n{clean}\n\nOur staff will confirm the latest package price. 😊",
            "hotel" => $"💰 I noted your room price request:\n\n{clean}\n\nRoom price can vary by date, room type, and availability.\nOur staff will confirm the latest price. 😊",
            "tuition" => $"💰 I noted your fee inquiry:\n\n{clean}\n\nOur staff will confirm the class fees and schedule. 😊",
            "healthcare" => $"💰 I noted your fee inquiry:\n\n{clean}\n\nOur staff will confirm the latest fee and appointment details. 😊",
            _ => $"💰 I noted your price request:\n\n{clean}\n\nOur staff can confirm the exact details. 😊"
        };
    }

    private static string ContinueOpeningFlow(CustomerConversationState state, string normalized)
    {
        state.IsCompleted = true; state.CurrentStep = "Completed";
        if (AnyWord(normalized, "today", "now", "open")) return "⏰ For today's exact timing, please check with our staff because hours can change on holidays or special days. 😊";
        if (AnyWord(normalized, "weekend", "saturday", "sunday")) return "⏰ Weekend timing may differ depending on the business schedule. Our staff can confirm the latest weekend timing. 😊";
        if (AnyWord(normalized, "holiday", "poya", "special")) return "⏰ Holiday timing can change. Please contact staff for the latest update. 😊";
        return "You're welcome 😊 Type 'menu' if you need anything else.";
    }

    private static string ContinueLocationFlow(CustomerConversationState state, Dictionary<string, string> data, string clean, string normalized, ActionRoute? staffAction)
    {
        if (state.CurrentStep == "AskArea")
        {
            state.IsCompleted = true; state.CurrentStep = "Completed";
            return $"Thanks ✅ I noted your area:\n\n{clean}\n\nOur staff will confirm whether service/delivery is available there. 😊";
        }
        if (AnyWord(normalized, "directions", "map", "route", "google"))
        {
            state.CurrentStep = "AskArea";
            var reply = "📍 Sure 😊 Our staff can share the exact map link or direction details.\n\nPlease share your current area if you need route guidance.";
            return string.IsNullOrWhiteSpace(staffAction?.ActionUrl) ? reply : $"{reply}\n\n🔗 {staffAction.ActionUrl}";
        }
        if (normalized.Contains("delivery area") || normalized.Contains("service area") || normalized.Contains("near me"))
        {
            state.CurrentStep = "AskArea";
            return "📍 Service or delivery area depends on your location.\n\nPlease share your area name, and our staff will confirm availability. 😊";
        }
        state.IsCompleted = true; state.CurrentStep = "Completed";
        return "You're welcome 😊 Type 'menu' if you need anything else.";
    }

    private static string ContinueStaffFlow(CustomerConversationState state, Dictionary<string, string> data, string clean, string normalized, ActionRoute? staffAction)
    {
        if (state.CurrentStep == "AskHelpReason")
        {
            data["helpReason"] = clean;
            state.CurrentStep = "AskContactNumber";
            return "Got it 👩‍💼 Please share your name or contact number so our staff can help you faster.";
        }
        state.IsCompleted = true; state.CurrentStep = "Completed";
        if (AnyWord(normalized, "no", "skip", "later")) return "No problem 😊 Our staff will reply here as soon as possible.";
        var reply = $"Thank you ✅\n\nI've noted your request:\n{GetData(data, "helpReason")}\n\nOur staff will contact or reply to you soon. 😊";
        return string.IsNullOrWhiteSpace(staffAction?.ActionUrl) ? reply : $"{reply}\n\n🔗 You can also contact staff here:\n{staffAction.ActionUrl}";
    }

    private static string? SaveAndReply(Dictionary<string, string> data, string key, string value, string reply, CustomerConversationState state, string nextStep, bool final)
    {
        data[key] = value;
        state.CurrentStep = nextStep;
        state.IsCompleted = final;
        return reply;
    }

    private static Dictionary<string, string> ReadData(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new Dictionary<string, string>();
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(json) ?? new Dictionary<string, string>(); }
        catch { return new Dictionary<string, string>(); }
    }

    private static string WriteData(Dictionary<string, string> data) => JsonSerializer.Serialize(data);
    private static string GetData(Dictionary<string, string> data, string key) => data.TryGetValue(key, out var value) ? value : string.Empty;
    private static bool IsYesOrStaff(string normalized) => AnyWord(normalized, "yes", "ok", "okay", "sure", "staff", "contact", "call");
    private static bool IsThanksOrNo(string normalized) => AnyWord(normalized, "no", "thanks", "thank", "you");
    private static TenantMenuOption? MatchMenu(List<TenantMenuOption> menus, string msg)
    {
        if (Regex.IsMatch(msg, @"^[1-6]$") && int.TryParse(msg, out var no)) return menus.FirstOrDefault(x => x.OptionNumber == no);
        foreach (var m in menus)
        {
            var title = Normalize(m.OptionTitle);
            if (msg == title || ContainsPhraseOrWord(msg, title)) return m;
            if (Split(m.Keywords).Any(k => ContainsPhraseOrWord(msg, k) || ContainsPhraseOrWord(k, msg))) return m;
        }
        return null;
    }

    private static ActionRoute? MatchAction(List<ActionRoute> actions, string msg)
    {
        foreach (var a in actions)
        {
            var keys = Split(a.TriggerKeywords).Concat(Split(a.Label)).Concat(Split(a.ActionType)).Concat(DefaultActionKeys(a));
            if (keys.Any(k => ContainsPhraseOrWord(msg, k))) return a;
        }
        return null;
    }

    private static string BuildMenu(string businessName, List<TenantMenuOption> menus, string? shortDescription)
    {
        var lines = string.Join("\n", menus.Select(x => $"{Keycap(x.OptionNumber)} {x.OptionTitle.Trim()}{(string.IsNullOrWhiteSpace(x.Emoji) ? "" : " " + x.Emoji.Trim())}"));
        var intro = $"Hi 👋 Welcome to {businessName}!";
        var description = TrimOrNull(shortDescription);
        if (!string.IsNullOrWhiteSpace(description))
        {
            intro = $"{intro}\n\n{Shorten(description, 220)}";
        }

        return $"{intro}\n\nHow can I help you today? 😊\n\n{lines}\n\nPlease reply with a number or option name.";
    }


    private static string BuildMenuIntroReply(TenantMenuOption option, ActionRoute? staffAction)
    {
        var url = string.IsNullOrWhiteSpace(option.ActionUrl) ? staffAction?.ActionUrl : option.ActionUrl;
        if (IsContactStaffMenu(option)) return StaffReply(option.ReplyMessage, url);
        var reply = option.ReplyMessage.Trim();
        if (option.ActionType?.Equals("ActionLink", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrWhiteSpace(url)) reply = $"{reply}\n\n🔗 {url.Trim()}";
        return reply;
    }
    private static string BuildMenuReply(TenantMenuOption option, ActionRoute? staffAction, string businessType)
    {
        var url = string.IsNullOrWhiteSpace(option.ActionUrl) ? staffAction?.ActionUrl : option.ActionUrl;
        if (IsContactStaffMenu(option))
        {
            var staff = StaffReply(option.ReplyMessage, url);
            return AppendOnce(staff, "Please tell us what you need help with. 😊", "what you need help");
        }
        var reply = option.ReplyMessage.Trim();
        reply = AppendOnce(reply, StartFollowUp(option.OptionNumber, Category(businessType), IsRetailBusinessType(businessType)), DuplicateHint(option.OptionNumber));
        if (option.ActionType?.Equals("ActionLink", StringComparison.OrdinalIgnoreCase) == true && !string.IsNullOrWhiteSpace(url)) reply = $"{reply}\n\n🔗 {url.Trim()}";
        return reply;
    }

    private static string RetailFollowup(string reply, TenantMenuOption option)
    {
        var title = Normalize(option.OptionTitle);
        if (option.OptionNumber == 1 || title.Contains("services"))
            return reply.Contains("product", StringComparison.OrdinalIgnoreCase) && reply.Contains("model", StringComparison.OrdinalIgnoreCase) ? reply : $"{reply}\n\nWhat product are you looking for? You can reply with a product name or model. 😊";
        if (option.OptionNumber == 2 || title.Contains("price"))
            return reply.Contains("product name", StringComparison.OrdinalIgnoreCase) || reply.Contains("latest price", StringComparison.OrdinalIgnoreCase) ? reply : $"{reply}\n\nPlease tell us the product name or model, and our staff will confirm the latest price. 😊";
        return reply;
    }

    private static string? ContextReply(string? intent, string msg, string category, bool retail)
    {
        if (intent == "ContactStaffInquiry") return "👩‍💼 Thank you. Our staff can help you with this.\n\nPlease share your contact number or wait for our team to respond.";
        if (retail && (intent == "ServicesInquiry" || intent == "ProductInquiry")) return RetailServiceReply(msg);
        if (retail && intent == "PriceInquiry") return RetailPriceReply(msg);
        var clean = Clean(msg);
        return category switch
        {
            "salon" when intent is "AppointmentInquiry" or "ServiceInquiry" => $"Great ✂️ I noted your appointment request:\n\n{clean}\n\nOur staff will confirm the available slot and service details. 😊",
            "restaurant" when intent is "FoodOrderInquiry" or "ServiceInquiry" => $"Great 🍽️ I noted your order request:\n\n{clean}\n\nPlease confirm delivery or pickup. Our staff will confirm availability and total price. 😊",
            "playzone" when intent is "PlayzoneBookingInquiry" or "ServiceInquiry" => $"Great 🎈 I noted your playzone booking request:\n\n{clean}\n\nOur staff will confirm the available slot and package details. 😊",
            "hotel" when intent is "RoomBookingInquiry" or "ServiceInquiry" => $"Great 🏨 I noted your room reservation request:\n\n{clean}\n\nOur staff will confirm room availability, price, and booking details. 😊",
            "tuition" when intent is "ClassInquiry" or "ServiceInquiry" => $"Great 🎓 I noted your class inquiry:\n\n{clean}\n\nOur staff will confirm subject availability, class time, and fees. 😊",
            "healthcare" when intent is "HealthcareAppointmentInquiry" or "ServiceInquiry" => $"Thank you 🏥 I noted your appointment request:\n\n{clean}\n\nOur staff will confirm the available time and next steps. 😊",
            "custom" when intent == "ServiceInquiry" => $"Sure 😊 I noted your request:\n\n{clean}\n\nOur staff can help you with the next step.",
            _ => null
        };
    }

    private static string RetailServiceReply(string msg) => $"Sure 😊 You are looking for {Clean(msg)}.\n\nStock and latest price can change daily. Please share the storage/color you need, or our staff can confirm availability for you. 👩‍💼";
    private static string RetailPriceReply(string msg) => $"💰 {Clean(msg)} price depends on storage, color, and current stock.\n\nPlease share the exact storage/color you need, or our staff will confirm the latest price for you. 😊";
    private static string RetailProductReply(string msg) => $"Sure 😊 We can help you with {Clean(msg)}.\n\nStock, price, and warranty can change depending on model and availability. Please share the exact model/color/storage, or contact staff for confirmation. 👩‍💼";

    private static string IntentForMenu(TenantMenuOption option, string businessType)
    {
        var title = Normalize(option.OptionTitle);
        if (IsContactStaffMenu(option)) return "ContactStaffFlow";
        if (option.OptionNumber == 3 || title.Contains("opening") || title.Contains("hours") || title.Contains("schedule")) return "OpeningHoursFlow";
        if (option.OptionNumber == 4 || title.Contains("location")) return "LocationFlow";
        var category = Category(businessType);
        if (option.OptionNumber == 2)
        {
            return IsRetailBusinessType(businessType) ? "RetailPriceFlow" : $"{ToPascal(category)}PriceFlow";
        }
        if (option.OptionNumber == 1)
        {
            return IsRetailBusinessType(businessType) ? "RetailServicesFlow" : $"{ToPascal(category)}ServiceFlow";
        }
        return "ServiceInquiry";
    }

    private static string IntentForAction(ActionRoute action, string businessType)
    {
        if (IsContactStaffAction(action)) return "ContactStaffInquiry";
        return Category(businessType) switch
        {
            "salon" => "AppointmentInquiry",
            "restaurant" => "FoodOrderInquiry",
            "playzone" => "PlayzoneBookingInquiry",
            "hotel" => "RoomBookingInquiry",
            "tuition" => "ClassInquiry",
            "healthcare" => "HealthcareAppointmentInquiry",
            _ => IsRetailBusinessType(businessType) ? "ProductInquiry" : "ServiceInquiry"
        };
    }

    private static string ActionStartReply(ActionRoute action, string category)
    {
        var service = string.IsNullOrWhiteSpace(action.ServiceName) ? action.Label : action.ServiceName;
        return category switch
        {
            "salon" => $"Sure! ✂️ I can help you with {service}.\n\nPlease tell me:\n📅 Preferred date\n⏰ Preferred time\n💇 Service you need",
            "restaurant" => $"Sure! 🍽️ I can help you with {service}.\n\nPlease tell me:\n📋 Items you want\n🛵 Delivery or pickup\n📍 Your location if delivery is needed",
            "playzone" => $"Sure! 🎈 I can help you with {service}.\n\nPlease tell me:\n📅 Date\n⏰ Time\n👧 Number of kids",
            "hotel" => $"Sure! 🏨 I can help you with {service}.\n\nPlease tell me:\n📅 Check-in date\n🛏️ Number of nights\n👥 Number of guests",
            "tuition" => $"Sure! 🎓 I can help you with {service}.\n\nPlease tell me:\n📚 Subject\n🎒 Grade or class\n⏰ Preferred time",
            _ => $"Sure! 😊 I can help you with {service}.\n\nPlease share the required details so I can guide you better."
        };
    }

    private static string StaffReply(string? baseMessage, string? url)
    {
        var reply = string.IsNullOrWhiteSpace(baseMessage) ? "👩‍💼 Sure, our staff can help you.\n\nPlease share your name, contact number, and what product or support you need." : baseMessage.Trim();
        return string.IsNullOrWhiteSpace(url) ? reply : $"{reply}\n\nYou can also contact us here:\n🔗 {url.Trim()}";
    }

    private static string? BusinessProfileAnswer(string normalized, TenantBusinessProfile? profile, ActionRoute? staffAction)
    {
        if (profile is null) return null;

        if (AnyWord(normalized, "opening", "hours", "working hours", "time", "today open", "open", "close") && Has(profile.OpeningHours))
        {
            return $"⏰ Our opening hours:\n\n{profile.OpeningHours!.Trim()}";
        }

        if (AnyWord(normalized, "location", "address", "where", "map", "directions", "direction"))
        {
            var parts = new List<string>();
            if (Has(profile.Location)) parts.Add($"📍 Location: {profile.Location!.Trim()}");
            if (Has(profile.Address) && !string.Equals(profile.Address!.Trim(), profile.Location?.Trim(), StringComparison.OrdinalIgnoreCase)) parts.Add($"Address: {profile.Address.Trim()}");
            if (Has(profile.GoogleMapUrl)) parts.Add($"🔗 Map: {profile.GoogleMapUrl!.Trim()}");
            if (parts.Count > 0) return string.Join("\n", parts);
        }

        if (AnyWord(normalized, "payment", "payments", "cash", "card", "bank transfer", "pay") && Has(profile.PaymentMethods))
        {
            return $"💳 Payment methods:\n\n{profile.PaymentMethods!.Trim()}";
        }

        if (AnyWord(normalized, "warranty", "guarantee") && Has(profile.WarrantyInfo))
        {
            return $"🛡️ Warranty information:\n\n{profile.WarrantyInfo!.Trim()}";
        }

        if (AnyWord(normalized, "delivery", "deliver", "pickup", "store pickup", "service area") && Has(profile.DeliveryInfo))
        {
            return $"🛵 Delivery / pickup information:\n\n{profile.DeliveryInfo!.Trim()}";
        }

        if (AnyWord(normalized, "repair", "fix", "service support", "repair support") && Has(profile.RepairSupportInfo))
        {
            return $"🛠️ Repair support:\n\n{profile.RepairSupportInfo!.Trim()}";
        }

        if (AnyWord(normalized, "return", "exchange", "refund") && Has(profile.ReturnPolicy))
        {
            return $"🔁 Return / exchange policy:\n\n{profile.ReturnPolicy!.Trim()}";
        }

        if (AnyWord(normalized, "products", "services", "what do you sell", "what you sell", "available products") && Has(profile.ProductsOrServices))
        {
            return $"Sure 😊 We offer:\n\n{profile.ProductsOrServices!.Trim()}";
        }

        if (AnyWord(normalized, "contact", "staff", "call", "phone", "whatsapp", "email", "human", "agent", "manager", "help"))
        {
            var parts = new List<string> { "👩‍💼 Sure, our staff can help you." };
            if (Has(profile.ContactNumber)) parts.Add($"Phone: {profile.ContactNumber!.Trim()}");
            if (Has(profile.WhatsAppNumber)) parts.Add($"WhatsApp: {profile.WhatsAppNumber!.Trim()}");
            if (Has(profile.Email)) parts.Add($"Email: {profile.Email!.Trim()}");
            var url = TrimOrNull(profile.StaffContactUrl) ?? TrimOrNull(staffAction?.ActionUrl);
            if (!string.IsNullOrWhiteSpace(url)) parts.Add($"🔗 {url}");
            if (parts.Count > 1) return string.Join("\n", parts);
        }

        return null;
    }

    private static bool Has(string? value) => !string.IsNullOrWhiteSpace(value);
    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string Shorten(string value, int maxLength)
    {
        var clean = Clean(value);
        if (clean.Length <= maxLength) return clean;
        return clean[..maxLength].TrimEnd() + "...";
    }
    private static string? DirectAnswer(string message, List<BusinessKnowledgeAnswer> answers)
    {
        var msg = Normalize(message);
        foreach (var a in answers)
        {
            if (a.Question is null || string.IsNullOrWhiteSpace(a.AnswerText)) continue;
            var q = Normalize(a.Question.QuestionText);
            if (msg == q) return a.AnswerText.Trim();
            if (msg.Contains("opening hours") && q.Contains("opening hours")) return a.AnswerText.Trim();
            if (msg.Contains("contact") && q.Contains("contact")) return a.AnswerText.Trim();
            if (msg.Contains("location") && q.Contains("located")) return a.AnswerText.Trim();
            if (msg.Contains("price") && (q.Contains("price") || q.Contains("package"))) return a.AnswerText.Trim();
        }
        return null;
    }

    private static string ToPascal(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Custom" : char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
    }
    private static bool IsGreeting(string m) => AnyWord(m, "hi", "hello", "hey", "start", "menu", "vanakkam");
    private static bool IsReset(string m) => AnyWord(m, "cancel", "reset", "back");
    private static bool IsContactStaffAction(ActionRoute a) => a.ActionType.Equals("ContactStaff", StringComparison.OrdinalIgnoreCase) || a.Label.Contains("contact staff", StringComparison.OrdinalIgnoreCase);
    private static bool IsContactStaffMenu(TenantMenuOption o) => o.ActionType?.Equals("ContactStaff", StringComparison.OrdinalIgnoreCase) == true || o.OptionTitle.Contains("contact staff", StringComparison.OrdinalIgnoreCase);
    private static bool IsRetailBusinessType(string t) { var n = Normalize(t); return AnyWord(n, "retail", "mobile", "shop", "store", "accessories"); }
    private static string Category(string t) { var n = Normalize(t); if (n.Contains("salon")) return "salon"; if (n.Contains("restaurant")) return "restaurant"; if (n.Contains("playzone") || n.Contains("play zone")) return "playzone"; if (n.Contains("hotel")) return "hotel"; if (n.Contains("tuition")) return "tuition"; if (n.Contains("healthcare") || n.Contains("clinic") || n.Contains("medical") || n.Contains("doctor") || n.Contains("hospital")) return "healthcare"; return "custom"; }
    private static bool IsRetailProduct(string m) => m.Length >= 3 && (AnyWord(m, "iphone", "samsung", "oppo", "vivo", "redmi", "xiaomi", "huawei", "nokia", "charger", "earphone", "earphones", "headset", "power", "bank", "powerbank", "tempered", "glass", "cover", "case", "cable", "adapter", "memory", "sim") || Regex.IsMatch(m, @"\b[a-z]+\s*[a-z]*\s*\d{1,3}\s*(pro|plus|max|ultra|gb|tb)?\b", RegexOptions.IgnoreCase));
    private static IEnumerable<string> DefaultActionKeys(ActionRoute a) => IsContactStaffAction(a) ? new[] { "contact", "staff", "call", "phone", "support", "human", "agent", "manager", "price confirm", "stock check", "help" }.Select(Normalize) : Array.Empty<string>();
    private static bool AnyWord(string m, params string[] words) => words.Any(w => ContainsWord(m, w));
    private static bool ContainsPhraseOrWord(string m, string p) => !string.IsNullOrWhiteSpace(m) && !string.IsNullOrWhiteSpace(p) && (p.Contains(' ') ? m.Contains(p, StringComparison.OrdinalIgnoreCase) : ContainsWord(m, p));
    private static bool ContainsWord(string m, string w) => Regex.IsMatch(m, $@"(^|\s){Regex.Escape(w)}($|\s)", RegexOptions.IgnoreCase);
    private static List<string> Split(string? s) => string.IsNullOrWhiteSpace(s) ? new List<string>() : s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Normalize).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
    private static string Normalize(string? v) { var s = Regex.Replace((v ?? string.Empty).Trim().ToLowerInvariant(), @"[^\p{L}\p{Nd}\s]", " "); s = Regex.Replace(s, @"\s+", " ").Trim(); var om = Regex.Match(s, @"^option\s*0?([1-6])$"); if (om.Success) return om.Groups[1].Value; var nm = Regex.Match(s, @"^0?([1-6])$"); return nm.Success ? nm.Groups[1].Value : s; }
    private static string Clean(string s) { var clean = Regex.Replace((s ?? string.Empty).Trim(), @"\s+", " "); return string.IsNullOrWhiteSpace(clean) ? "this" : clean; }
    private static string Keycap(int n) => n is >= 1 and <= 9 ? $"{n}\uFE0F\u20E3" : n.ToString();
    private static bool Unknown(string r, AISetting s) => !string.IsNullOrWhiteSpace(s.UnknownAnswerMessage) ? string.Equals(r.Trim(), s.UnknownAnswerMessage.Trim(), StringComparison.OrdinalIgnoreCase) : r.Contains("do not have that information", StringComparison.OrdinalIgnoreCase) || r.Contains("don't have that information", StringComparison.OrdinalIgnoreCase) || r.Contains("do not have the latest", StringComparison.OrdinalIgnoreCase);
    private static bool GeminiFailed(string r) => r.StartsWith("Gemini API", StringComparison.OrdinalIgnoreCase) || r.Contains("Gemini API key", StringComparison.OrdinalIgnoreCase) || r.Contains("429 Too Many Requests", StringComparison.OrdinalIgnoreCase) || r.Contains("invalid api", StringComparison.OrdinalIgnoreCase) || r.Contains("timed out", StringComparison.OrdinalIgnoreCase);

    private void Log(string source, int tenantId, string customerPhone, string incoming, string normalized, int? optionNo, string? optionTitle, string? intent, string replySource, string stateAction)
    {
        _logger.LogInformation("AI reply route. tenantId={TenantId} source={Source} messageLength={MessageLength} matchedMenuOptionNumber={MatchedMenuOptionNumber} matchedMenuOptionTitle={MatchedMenuOptionTitle} currentIntent={CurrentIntent} replySource={ReplySource} stateAction={StateAction}", tenantId, source, incoming?.Length ?? 0, optionNo, optionTitle, intent, replySource, stateAction);
    }

    private sealed record CustomerIntent(bool Yes, bool NoClose, bool Delivery, bool Pickup, bool LocationArea, bool ContactNumber, bool Price, bool Stock, bool Warranty, bool Payment, bool OpeningTime, bool Direction, bool HumanSupport);

    private sealed record ActionRoute(string ActionType, string Label, string? ServiceName, string ActionUrl, string? TriggerKeywords);
}



















