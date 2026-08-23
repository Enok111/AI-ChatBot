using System.Text.RegularExpressions;

namespace WhatsAppAIBusiness.Api.Services;

public static class IndustryFlowDefaults
{
    public static IReadOnlyList<IndustryFlowTemplateDefinition> All { get; } = BuildAll();

    public static string GetBusinessCategory(string? businessType)
    {
        var normalized = Normalize(businessType);
        if (ContainsAny(normalized, "retail", "mobile", "shop", "store", "accessories")) return "Retail";
        if (ContainsAny(normalized, "salon", "saloon", "beauty", "spa")) return "Salon";
        if (ContainsAny(normalized, "restaurant", "cafe", "food", "bakery")) return "Restaurant";
        if (ContainsAny(normalized, "hotel", "resort", "villa", "guest house", "room")) return "Hotel";
        if (ContainsAny(normalized, "tuition", "class", "education", "institute", "academy")) return "Tuition";
        if (ContainsAny(normalized, "playzone", "play zone", "kids", "children", "arcade")) return "Playzone";
        if (ContainsAny(normalized, "clinic", "hospital", "doctor", "medical", "healthcare")) return "Healthcare";
        return "Custom";
    }

    public static IndustryFlowTemplateDefinition? GetTemplate(string industry, int optionNumber)
    {
        return All.FirstOrDefault(x => x.Industry.Equals(industry, StringComparison.OrdinalIgnoreCase) && x.OptionNumber == optionNumber)
            ?? All.FirstOrDefault(x => x.Industry == "Custom" && x.OptionNumber == optionNumber);
    }

    public static string DetectRetailCategory(string message)
    {
        var normalized = Normalize(message);
        if (ContainsAny(normalized, "repair", "fix", "screen", "battery", "software", "charging issue")) return "Repair";
        if (ContainsAny(normalized, "charger", "adapter", "cable", "fast charger", "type c", "usb")) return "Charger";
        if (ContainsAny(normalized, "earphone", "earphones", "headphone", "headphones", "headset", "airpods", "buds")) return "Earphones";
        if (ContainsAny(normalized, "cover", "case", "back cover", "phone cover")) return "Phone Cover";
        if (ContainsAny(normalized, "tempered", "glass", "protector")) return "Tempered Glass";
        if (ContainsAny(normalized, "power bank", "powerbank")) return "Power Bank";
        if (ContainsAny(normalized, "memory", "sd card", "card")) return "Memory Card";
        if (ContainsAny(normalized, "sim", "dialog", "mobitel", "airtel", "hutch")) return "SIM Card";
        if (ContainsAny(normalized, "iphone", "samsung", "oppo", "vivo", "redmi", "xiaomi", "huawei", "nokia", "mobile", "phone")) return "Mobile Phone";
        return string.IsNullOrWhiteSpace(message) ? "Product" : message.Trim();
    }

    public static string RetailDetailsQuestion(string category)
    {
        var c = Normalize(category);
        if (ContainsAny(c, "mobile phone", "phone", "iphone", "samsung", "oppo", "vivo", "redmi", "xiaomi")) return "Please share the model, storage, color, or exact variant you need. 📱";
        if (ContainsAny(c, "charger")) return "Please share your phone model and charger/cable type you need. 🔌";
        if (ContainsAny(c, "earphone", "headphone", "headset")) return "Do you need wired or wireless? You can also share brand or budget. 🎧";
        if (ContainsAny(c, "cover", "case")) return "Please share the phone model and cover type or color you prefer. 📱";
        if (ContainsAny(c, "tempered", "glass")) return "Please share the phone model and glass type if you know it. 🛡️";
        if (ContainsAny(c, "power bank", "powerbank")) return "What capacity, brand, or budget are you looking for? 🔋";
        if (ContainsAny(c, "memory")) return "What storage size do you need, and which device will you use it for? 💾";
        if (ContainsAny(c, "sim")) return "Which network do you need, and is it new, replacement, or data package? 📶";
        if (ContainsAny(c, "repair", "fix")) return "Please share the phone model and the issue. Our staff will confirm repair options. 🛠️";
        return "Please share the exact model, type, size, color, or requirement. 😊";
    }

    private static IReadOnlyList<IndustryFlowTemplateDefinition> BuildAll()
    {
        var list = new List<IndustryFlowTemplateDefinition>();
        AddRetail(list);
        AddSalon(list);
        AddRestaurant(list);
        AddHotel(list);
        AddTuition(list);
        AddPlayzone(list);
        AddHealthcare(list);
        AddCustom(list);
        return list;
    }

    private static void AddRetail(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Retail", 1, "RetailServices", "Retail Services", "Collect product or repair details.",
            Step("AskProductCategory", 1, "What product or support do you need? Example: phone, charger, earphones, cover, tempered glass, power bank, SIM, repair. 😊", "product", "category", "AskProductDetails"),
            Step("AskProductDetails", 2, "Please share the exact model/type/details you need. 😊", "details", "details", "AskDelivery"),
            Step("AskDelivery", 3, "Do you prefer delivery or store pickup? 🛵", "deliveryType", "deliveryType", "AskArea"),
            Step("AskArea", 4, "Please share your area or location. 📍", "location", "area", "AskContact"),
            Step("AskContact", 5, "Please share your contact number so staff can confirm stock, price, and warranty. 👩‍💼", "contactNumber", "contactNumber", "FinalSummary"),
            Final(6)));
        list.Add(SimplePrice("Retail", "RetailPrices", "Retail Prices", "Which product price do you want to check? Please share product name/model. 💰"));
        AddCommonOptions(list, "Retail");
    }

    private static void AddSalon(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Salon", 1, "SalonAppointment", "Salon Appointment", "Collect service, date/time, and contact.",
            Step("AskService", 1, "What salon service do you need? Example: haircut, facial, hair color, makeup. ✂️", "service", "service", "AskDateTime"),
            Step("AskDateTime", 2, "What date and time do you prefer? ⏰", "dateTime", "dateTime", "AskContact"),
            Step("AskContact", 3, "Please share your name or contact number. 😊", "contactNumber", "contactNumber", "FinalSummary"),
            Final(4)));
        list.Add(SimplePrice("Salon", "SalonPrices", "Salon Prices", "Which service price do you want to know? 💇"));
        AddCommonOptions(list, "Salon");
    }

    private static void AddRestaurant(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Restaurant", 1, "RestaurantOrder", "Restaurant Order", "Collect order, delivery, and contact details.",
            Step("AskItem", 1, "What food item would you like to order? 🍽️", "item", "item", "AskQuantity"),
            Step("AskQuantity", 2, "How many portions do you need?", "quantity", "quantity", "AskDelivery"),
            Step("AskDelivery", 3, "Delivery or pickup? 🛵", "deliveryType", "deliveryType", "AskArea"),
            Step("AskArea", 4, "If delivery, please share your area. If pickup, type pickup. 📍", "location", "area", "AskContact"),
            Step("AskContact", 5, "Please share your contact number. 😊", "contactNumber", "contactNumber", "FinalSummary"),
            Final(6)));
        list.Add(SimplePrice("Restaurant", "RestaurantMenuPrices", "Menu / Prices", "Which menu item or category price do you want to know? 🍽️"));
        AddCommonOptions(list, "Restaurant");
    }

    private static void AddHotel(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Hotel", 1, "HotelReservation", "Hotel Reservation", "Collect room reservation details.",
            Step("AskRoomType", 1, "What room type are you looking for? 🏨", "roomType", "roomType", "AskStayDetails"),
            Step("AskStayDetails", 2, "Please share check-in date, number of nights, and guests. 📅", "details", "stayDetails", "AskContact"),
            Step("AskContact", 3, "Please share your contact number. 😊", "contactNumber", "contactNumber", "FinalSummary"),
            Final(4)));
        list.Add(SimplePrice("Hotel", "HotelRoomPrices", "Room Prices", "Which room type and date do you want a price for? 🏨"));
        AddCommonOptions(list, "Hotel");
    }

    private static void AddTuition(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Tuition", 1, "TuitionClassInquiry", "Class Inquiry", "Collect subject, grade, mode, and contact.",
            Step("AskSubject", 1, "What subject are you interested in? 🎓", "subject", "subject", "AskGrade"),
            Step("AskGrade", 2, "Which grade or class?", "grade", "gradeClass", "AskMode"),
            Step("AskMode", 3, "Do you prefer online or physical class?", "mode", "classMode", "AskContact"),
            Step("AskContact", 4, "Please share your contact number. 😊", "contactNumber", "contactNumber", "FinalSummary"),
            Final(5)));
        list.Add(SimplePrice("Tuition", "TuitionFees", "Class Fees", "Which subject and class fee do you want to know? 🎓"));
        AddCommonOptions(list, "Tuition");
    }

    private static void AddPlayzone(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Playzone", 1, "PlayzoneBooking", "Playzone Booking", "Collect playzone booking details.",
            Step("AskDateTime", 1, "What date and time do you prefer? 🎈", "dateTime", "dateTime", "AskKids"),
            Step("AskKids", 2, "How many kids will join?", "quantity", "kidsCount", "AskPackage"),
            Step("AskPackage", 3, "Which package or event type? Example: hourly play, birthday package. 🎂", "package", "packageType", "AskContact"),
            Step("AskContact", 4, "Please share your contact number. 😊", "contactNumber", "contactNumber", "FinalSummary"),
            Final(5)));
        list.Add(SimplePrice("Playzone", "PlayzonePackages", "Packages / Prices", "Which package price do you want to know? 🎈"));
        AddCommonOptions(list, "Playzone");
    }

    private static void AddHealthcare(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Healthcare", 1, "HealthcareAppointment", "Healthcare Appointment", "Collect appointment details safely.",
            Step("AskService", 1, "Which service or doctor do you need? 🏥", "service", "serviceOrDoctor", "AskDateTime"),
            Step("AskDateTime", 2, "What date and time do you prefer?", "dateTime", "dateTime", "AskContact"),
            Step("AskContact", 3, "Please share patient name or contact number. For emergencies, contact clinic staff or emergency service immediately. 😊", "contactNumber", "patientContact", "FinalSummary"),
            Final(4)));
        list.Add(SimplePrice("Healthcare", "HealthcareFees", "Healthcare Fees", "Which service or consultation fee do you want to know? 🏥"));
        AddCommonOptions(list, "Healthcare");
    }

    private static void AddCustom(List<IndustryFlowTemplateDefinition> list)
    {
        list.Add(Template("Custom", 1, "CustomServiceInquiry", "Service Inquiry", "Collect generic service request details.",
            Step("AskRequirement", 1, "What do you need help with? 😊", "requirement", "requirement", "AskDetails"),
            Step("AskDetails", 2, "Please share a few more details.", "details", "details", "AskContact"),
            Step("AskContact", 3, "Please share your contact number if staff should follow up.", "contactNumber", "contactNumber", "FinalSummary"),
            Final(4)));
        list.Add(SimplePrice("Custom", "CustomPrices", "Prices", "What price details do you need? 💰"));
        AddCommonOptions(list, "Custom");
    }

    private static void AddCommonOptions(List<IndustryFlowTemplateDefinition> list, string industry)
    {
        list.Add(Template(industry, 3, $"{industry}OpeningHours", "Opening Hours / Schedule", "Collect timing question.",
            Step("AskTimingType", 1, industry == "Healthcare" ? "Do you need today's timing, doctor availability, or holiday timing? 🏥" : "Do you want today's timing, weekend timing, or holiday timing? ⏰", "timing", "timingType", "FinalSummary"),
            Final(2)));
        list.Add(Template(industry, 4, $"{industry}Location", "Location / Directions", "Collect location or service area question.",
            Step("AskLocationHelp", 1, "Do you need directions, map link, nearby area, or service/delivery area details? 📍", "location", "locationRequest", "FinalSummary"),
            Final(2)));
        list.Add(Template(industry, 5, $"{industry}ContactStaff", "Contact Staff", "Collect support issue and contact.",
            Step("AskIssue", 1, "Please tell us what you need help with. 👩‍💼", "issue", "issue", "AskContact"),
            Step("AskContact", 2, "Please share your contact number so staff can help you faster. 😊", "contactNumber", "contactNumber", "FinalSummary"),
            Final(3)));
    }

    private static IndustryFlowTemplateDefinition SimplePrice(string industry, string flowKey, string title, string question)
    {
        return Template(industry, 2, flowKey, title, "Collect price/fee request.",
            Step("AskPriceRequest", 1, question, "priceRequest", "priceRequest", "FinalSummary"),
            Final(2));
    }

    private static IndustryFlowTemplateDefinition Template(string industry, int option, string key, string title, string? description, params IndustryFlowStepDefinition[] steps)
    {
        return new IndustryFlowTemplateDefinition(industry, option, key, title, description, steps.ToList());
    }

    private static IndustryFlowStepDefinition Step(string key, int order, string question, string? inputType, string? saveAs, string? next)
    {
        return new IndustryFlowStepDefinition(key, order, question, inputType, saveAs, next, false);
    }

    private static IndustryFlowStepDefinition Final(int order)
    {
        return new IndustryFlowStepDefinition("FinalSummary", order, "Final summary", null, null, null, true);
    }

    private static bool ContainsAny(string normalized, params string[] terms)
    {
        return terms.Any(term => normalized.Contains(Normalize(term), StringComparison.OrdinalIgnoreCase));
    }

    private static string Normalize(string? value)
    {
        var text = Regex.Replace((value ?? string.Empty).Trim().ToLowerInvariant(), @"[^\p{L}\p{Nd}\s]", " ");
        return Regex.Replace(text, @"\s+", " ").Trim();
    }
}

public sealed record IndustryFlowTemplateDefinition(
    string Industry,
    int OptionNumber,
    string FlowKey,
    string FlowTitle,
    string? Description,
    List<IndustryFlowStepDefinition> Steps);

public sealed record IndustryFlowStepDefinition(
    string StepKey,
    int StepOrder,
    string BotQuestionTemplate,
    string? ExpectedInputType,
    string? SaveAsField,
    string? NextStepKey,
    bool IsCompletionStep);
