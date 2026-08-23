using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.DTOs.MenuOptions;
using WhatsAppAIBusiness.Api.Models;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Services;

public class MenuOptionService : IMenuOptionService
{
    private readonly AppDbContext _dbContext;

    public MenuOptionService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<MenuOptionDto>> GetOrCreateAsync(int tenantId)
    {
        var options = await GetOrCreateTenantOptionsAsync(tenantId);
        return options.Select(MapToDto).ToList();
    }

    public async Task<List<TenantMenuOption>> GetOrCreateEnabledOptionsAsync(int tenantId)
    {
        var options = await GetOrCreateTenantOptionsAsync(tenantId);
        return options
            .Where(x => x.IsEnabled)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.OptionNumber)
            .ToList();
    }

    public async Task<List<MenuOptionDto>> SaveAsync(int tenantId, List<MenuOptionDto> options)
    {
        if (options is null || options.Count == 0)
        {
            throw new InvalidOperationException("At least one menu option is required.");
        }

        await EnsureTenantExistsAsync(tenantId);
        ValidateOptions(options);

        var existing = await _dbContext.TenantMenuOptions
            .Where(x => x.TenantId == tenantId)
            .ToListAsync();

        var incomingNumbers = options.Select(x => x.OptionNumber).ToHashSet();
        var removed = existing.Where(x => !incomingNumbers.Contains(x.OptionNumber)).ToList();
        _dbContext.TenantMenuOptions.RemoveRange(removed);

        foreach (var dto in options)
        {
            var entity = existing.FirstOrDefault(x => x.OptionNumber == dto.OptionNumber);
            if (entity is null)
            {
                entity = new TenantMenuOption
                {
                    TenantId = tenantId,
                    CreatedAt = DateTime.UtcNow
                };
                _dbContext.TenantMenuOptions.Add(entity);
            }

            Apply(dto, entity);
            entity.UpdatedAt = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync();
        return await GetOrCreateAsync(tenantId);
    }

    public async Task<List<MenuOptionDto>> ResetDefaultsAsync(int tenantId)
    {
        var tenant = await GetTenantAsync(tenantId);
        var existing = await _dbContext.TenantMenuOptions
            .Where(x => x.TenantId == tenantId)
            .ToListAsync();

        _dbContext.TenantMenuOptions.RemoveRange(existing);
        await _dbContext.SaveChangesAsync();

        _dbContext.TenantMenuOptions.AddRange(CreateDefaultOptions(tenant));
        await _dbContext.SaveChangesAsync();

        return await GetOrCreateAsync(tenantId);
    }

    private async Task<List<TenantMenuOption>> GetOrCreateTenantOptionsAsync(int tenantId)
    {
        var options = await LoadTenantOptionsAsync(tenantId);
        if (options.Count > 0)
        {
            return options;
        }

        var tenant = await GetTenantAsync(tenantId);
        _dbContext.TenantMenuOptions.AddRange(CreateDefaultOptions(tenant));
        await _dbContext.SaveChangesAsync();

        return await LoadTenantOptionsAsync(tenantId);
    }

    private Task<List<TenantMenuOption>> LoadTenantOptionsAsync(int tenantId)
    {
        return _dbContext.TenantMenuOptions
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId)
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.OptionNumber)
            .ToListAsync();
    }

    private async Task<Tenant> GetTenantAsync(int tenantId)
    {
        return await _dbContext.Tenants.FirstOrDefaultAsync(x => x.TenantId == tenantId)
            ?? throw new InvalidOperationException("Tenant not found.");
    }

    private async Task EnsureTenantExistsAsync(int tenantId)
    {
        if (!await _dbContext.Tenants.AnyAsync(x => x.TenantId == tenantId))
        {
            throw new InvalidOperationException("Tenant not found.");
        }
    }

    private static void ValidateOptions(List<MenuOptionDto> options)
    {
        var duplicate = options
            .GroupBy(x => x.OptionNumber)
            .FirstOrDefault(x => x.Count() > 1);

        if (duplicate is not null)
        {
            throw new InvalidOperationException($"Menu option number {duplicate.Key} is duplicated.");
        }

        foreach (var option in options)
        {
            if (option.OptionNumber < 1 || option.OptionNumber > 6)
            {
                throw new InvalidOperationException("Menu option number must be between 1 and 6.");
            }

            if (string.IsNullOrWhiteSpace(option.OptionTitle))
            {
                throw new InvalidOperationException("Menu option title is required.");
            }

            if (string.IsNullOrWhiteSpace(option.ReplyMessage))
            {
                throw new InvalidOperationException("Menu option reply message is required.");
            }
        }
    }

    private static void Apply(MenuOptionDto dto, TenantMenuOption entity)
    {
        entity.OptionNumber = dto.OptionNumber;
        entity.OptionTitle = dto.OptionTitle.Trim();
        entity.Emoji = NormalizeOptional(dto.Emoji, 20);
        entity.Keywords = NormalizeOptional(dto.Keywords, 500);
        entity.ReplyMessage = dto.ReplyMessage.Trim();
        entity.ActionType = NormalizeOptional(dto.ActionType, 50);
        entity.ActionUrl = NormalizeOptional(dto.ActionUrl, 500);
        entity.IsEnabled = dto.IsEnabled;
        entity.DisplayOrder = dto.DisplayOrder == 0 ? dto.OptionNumber : dto.DisplayOrder;
    }

    private static string? NormalizeOptional(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    private static MenuOptionDto MapToDto(TenantMenuOption option)
    {
        return new MenuOptionDto
        {
            MenuOptionId = option.MenuOptionId,
            OptionNumber = option.OptionNumber,
            OptionTitle = option.OptionTitle,
            Emoji = option.Emoji,
            Keywords = option.Keywords,
            ReplyMessage = option.ReplyMessage,
            ActionType = option.ActionType,
            ActionUrl = option.ActionUrl,
            IsEnabled = option.IsEnabled,
            DisplayOrder = option.DisplayOrder
        };
    }

    private static List<TenantMenuOption> CreateDefaultOptions(Tenant tenant)
    {
        var businessType = (tenant.BusinessType ?? "Custom").Trim().ToLowerInvariant();

        if (businessType.Contains("playzone"))
        {
            return Build(tenant.TenantId, new[]
            {
                Option(1, "Book Playzone", "🎈", "book, booking, playzone, play zone, slot, kids, children, reserve", "🎈 Sure, I can help you book a playzone slot.\n\nPlease share the date, time, and number of kids so our staff can confirm availability.", "Info"),
                Option(2, "Prices", "💰", "price, prices, cost, fee, rate, how much, package", "💰 Prices depend on the package, duration, and number of kids.\n\nPlease tell us the date and number of kids, and our staff will confirm the latest price. 😊", "Info"),
                Option(3, "Opening Hours", "⏰", "opening, opening hours, time, working hours, open, close, today open", "⏰ Please contact our staff for today's latest playzone opening hours.", "Info"),
                Option(4, "Location", "📍", "location, address, where, map, place, shop location", "📍 Please contact our staff for the exact playzone location and directions. 😊", "Info"),
                Option(5, "Contact Staff", "👩‍💼", "contact, staff, call, phone, support, human, agent, manager, help", "👩‍💼 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what help you need. 😊", "ContactStaff")
            });
        }

        if (businessType.Contains("salon"))
        {
            return Build(tenant.TenantId, new[]
            {
                Option(1, "Book Appointment", "✂️", "book, booking, appointment, salon appointment, reserve", "✂️ Sure, I can help you book an appointment.\n\nPlease share your preferred date, time, and the service you need.", "Info"),
                Option(2, "Services & Prices", "💇", "services, prices, service prices, hair, beauty, package, cost, fee", "💇 Service prices depend on the service and styling needs.\n\nPlease tell us the service you want, and our staff will confirm the latest price. 😊", "Info"),
                Option(3, "Opening Hours", "⏰", "opening, opening hours, time, working hours, open, close, today open", "⏰ Please contact our staff for today's latest salon opening hours.", "Info"),
                Option(4, "Location", "📍", "location, address, where, map, place, salon location", "📍 Please contact our staff for the exact salon location and directions. 😊", "Info"),
                Option(5, "Contact Staff", "👩‍💼", "contact, staff, call, phone, support, human, agent, manager, help", "👩‍💼 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what help you need. 😊", "ContactStaff")
            });
        }

        if (businessType.Contains("restaurant"))
        {
            return Build(tenant.TenantId, new[]
            {
                Option(1, "Order Food", "🍽️", "order, food order, buy food, takeaway, pickup", "🍽️ Sure, I can help you place an order.\n\nPlease share the items you want, quantity, and whether you need delivery or pickup.", "Info"),
                Option(2, "Menu & Prices", "📋", "menu, prices, food menu, price, cost, rate, package", "📋 Menu prices can change based on availability.\n\nPlease tell us what item you are looking for, and our staff will confirm the latest price. 😊", "Info"),
                Option(3, "Delivery Details", "🛵", "delivery, deliver, pickup, area, address, rider", "🛵 Delivery depends on your location and order details.\n\nPlease share your area so our staff can confirm delivery availability.", "Info"),
                Option(4, "Opening Hours", "⏰", "opening, opening hours, time, working hours, open, close, today open", "⏰ Please contact our staff for today's latest restaurant opening hours.", "Info"),
                Option(5, "Location", "📍", "location, address, where, map, place, restaurant location", "📍 Please contact our staff for the exact restaurant location and directions. 😊", "Info"),
                Option(6, "Contact Staff", "👨‍🍳", "contact, staff, call, phone, support, human, agent, manager, help", "👨‍🍳 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what help you need. 😊", "ContactStaff")
            });
        }

        if (businessType.Contains("hotel"))
        {
            return Build(tenant.TenantId, new[]
            {
                Option(1, "Reserve Room", "🏨", "reserve, reservation, room booking, book room, hotel booking", "🏨 Sure, I can help you reserve a room.\n\nPlease share your check-in date, check-out date, and number of guests.", "Info"),
                Option(2, "Room Types & Prices", "🛏️", "rooms, room types, prices, price, cost, rate, package", "🛏️ Room prices depend on room type, dates, and availability.\n\nPlease share your dates and guest count, and our staff will confirm the latest price. 😊", "Info"),
                Option(3, "Check-in / Check-out", "⏰", "check in, check out, checkout, checkin, time", "⏰ Please contact our staff for the latest check-in and check-out details.", "Info"),
                Option(4, "Location", "📍", "location, address, where, map, place, hotel location", "📍 Please contact our staff for the exact hotel location and directions. 😊", "Info"),
                Option(5, "Contact Staff", "👩‍💼", "contact, staff, call, phone, support, human, agent, manager, help", "👩‍💼 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what help you need. 😊", "ContactStaff")
            });
        }

        if (businessType.Contains("tuition"))
        {
            return Build(tenant.TenantId, new[]
            {
                Option(1, "Join Class", "🎓", "join, class, admission, enroll, tuition class", "🎓 Sure, I can help you join a class.\n\nPlease share the student's grade, subject, and contact number.", "Info"),
                Option(2, "Subjects & Fees", "📚", "subjects, fees, price, prices, cost, class fee, package", "📚 Fees depend on the subject, grade, and class type.\n\nPlease tell us the subject and grade, and our staff will confirm the latest fee. 😊", "Info"),
                Option(3, "Class Schedule", "🗓️", "schedule, class schedule, time, timetable, days", "🗓️ Please contact our staff for the latest class schedule.", "Info"),
                Option(4, "Location", "📍", "location, address, where, map, place, class location", "📍 Please contact our staff for the exact class location and directions. 😊", "Info"),
                Option(5, "Contact Staff", "👨‍🏫", "contact, staff, call, phone, support, human, agent, manager, help", "👨‍🏫 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what help you need. 😊", "ContactStaff")
            });
        }

        if (businessType.Contains("retail") || businessType.Contains("shop") || businessType.Contains("mobile"))
        {
            return BuildRetail(tenant.TenantId);
        }

        return Build(tenant.TenantId, new[]
        {
            Option(1, "Services", "🧩", "services, service, products, items, what do you sell, sell, available", "🧩 We provide business services and support.\n\nPlease tell us what you are looking for, and our staff will guide you. 😊", "Info"),
            Option(2, "Prices", "💰", "price, prices, cost, fee, rate, how much, package", "💰 Prices depend on the product or service.\n\nPlease tell us what you need, and our staff will confirm the latest price. 😊", "Info"),
            Option(3, "Opening Hours", "⏰", "opening, opening hours, time, working hours, open, close, today open", "⏰ Please contact our staff for today's latest opening hours.", "Info"),
            Option(4, "Location", "📍", "location, address, where, map, place, shop location", "📍 Please contact our staff for the exact location and directions. 😊", "Info"),
            Option(5, "Contact Staff", "👩‍💼", "contact, staff, call, phone, support, human, agent, manager, help", "👩‍💼 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what help you need. 😊", "ContactStaff")
        });
    }

    private static List<TenantMenuOption> BuildRetail(int tenantId)
    {
        return Build(tenantId, new[]
        {
            Option(1, "Services", "🛍️", "services, service, products, items, what do you sell, sell, available, mobile, accessories", "🛍️ We provide mobile phone sales, phone accessories, chargers, earphones, phone covers, tempered glass, power banks, memory cards, SIM cards, and basic mobile repair support.", "Info"),
            Option(2, "Prices", "💰", "price, prices, cost, fee, rate, how much, package", "💰 Prices depend on the product brand, model, and availability.\n\nPlease tell us the product name or model you are looking for, and our staff will confirm the latest price. 😊", "Info"),
            Option(3, "Opening Hours", "⏰", "opening, opening hours, time, working hours, open, close, today open", "⏰ We are open Monday to Saturday from 9:00 AM to 6:00 PM. We are closed on Sunday.", "Info"),
            Option(4, "Location", "📍", "location, address, where, map, place, shop location", "📍 Our shop is located in Jaffna, Sri Lanka.\n\nPlease contact our staff if you need the exact map location or directions. 😊", "Info"),
            Option(5, "Contact Staff", "👩‍💼", "contact, staff, call, phone, support, human, agent, manager, help", "👩‍💼 Sure, I can connect you with our staff.\n\nPlease share your name, contact number, and what product or support you need. 😊", "ContactStaff")
        });
    }

    private static List<TenantMenuOption> Build(int tenantId, IEnumerable<DefaultMenuOption> defaults)
    {
        return defaults.Select(x => new TenantMenuOption
        {
            TenantId = tenantId,
            OptionNumber = x.OptionNumber,
            OptionTitle = x.OptionTitle,
            Emoji = x.Emoji,
            Keywords = x.Keywords,
            ReplyMessage = x.ReplyMessage,
            ActionType = x.ActionType,
            IsEnabled = true,
            DisplayOrder = x.OptionNumber,
            CreatedAt = DateTime.UtcNow
        }).ToList();
    }

    private static DefaultMenuOption Option(
        int optionNumber,
        string optionTitle,
        string emoji,
        string keywords,
        string replyMessage,
        string actionType)
    {
        return new DefaultMenuOption(optionNumber, optionTitle, emoji, keywords, replyMessage, actionType);
    }

    private sealed record DefaultMenuOption(
        int OptionNumber,
        string OptionTitle,
        string Emoji,
        string Keywords,
        string ReplyMessage,
        string ActionType);
}
