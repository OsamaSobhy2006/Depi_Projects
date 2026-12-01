using System.Text;
using System.Text.RegularExpressions;
using CampusOne.Application.DTOs.AI;
using CampusOne.Application.Interfaces.AI;
using CampusOne.Domain.Entities.AI;
using CampusOne.Domain.Enums;
using CampusOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CampusOne.Services.AI;

public class AiOrchestrator : IAiOrchestrator
{
    private readonly IRagService _ragService;
    private readonly IAiIntentClassifier _intentClassifier;
    private readonly ApplicationDbContext _context;

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "what", "where", "when", "who", "how", "is", "are", "the", "a", "an",
        "of", "in", "on", "at", "to", "for", "with", "about", "any", "me",
        "my", "can", "do", "does", "there", "list", "show", "find",
        "ما", "هو", "هي", "ماهي", "ماهو", "اين", "أين", "متى", "كيف", "هل",
        "في", "من", "على", "الى", "إلى", "عن", "مع", "لي", "اللي", "التي",
        "الذي", "عايز", "عاوز", "اعرف", "أعرف", "هات", "اظهر", "أظهر"
    };

    public AiOrchestrator(
        IRagService ragService,
        IAiIntentClassifier intentClassifier,
        ApplicationDbContext context)
    {
        _ragService = ragService;
        _intentClassifier = intentClassifier;
        _context = context;
    }

    public async Task<AiChatResponse> AskAsync(
        AiChatRequest request,
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Question))
            throw new ArgumentException("Question cannot be empty.", nameof(request));

        var conversation = await _context.AiConversations
            .FirstOrDefaultAsync(
                c => c.Id == request.ConversationId && c.UserId == userId,
                cancellationToken);

        if (conversation == null)
            throw new KeyNotFoundException("Conversation not found.");

        var question = request.Question.Trim();

        var userMessage = new AiMessage
        {
            ConversationId = conversation.Id,
            Sender = "user",
            Content = question,
            CreatedAt = DateTime.UtcNow
        };

        _context.AiMessages.Add(userMessage);
        conversation.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        var intent = await _intentClassifier.ClassifyAsync(question, cancellationToken);
        var result = await HandleIntentAsync(intent, question, cancellationToken);

        var assistantMessage = new AiMessage
        {
            ConversationId = conversation.Id,
            Sender = "assistant",
            Content = result.Answer,
            CreatedAt = DateTime.UtcNow
        };

        _context.AiMessages.Add(assistantMessage);
        conversation.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        return result;
    }

    private async Task<AiChatResponse> HandleIntentAsync(
        AiIntent intent,
        string question,
        CancellationToken cancellationToken)
    {
        var isArabic = IsArabic(question);
        var intentName = intent.ToString();

        if (string.Equals(intentName, "Library", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(intentName, "Books", StringComparison.OrdinalIgnoreCase))
        {
            return await HandleLibraryAsync(question, isArabic, cancellationToken);
        }

        return intent switch
        {
            AiIntent.UniversityDocument => await _ragService.AskAsync(question, cancellationToken),
            AiIntent.Events => await HandleEventsAsync(question, isArabic, cancellationToken),
            AiIntent.Announcements => await HandleAnnouncementsAsync(question, isArabic, cancellationToken),
            AiIntent.Clubs => await HandleClubsAsync(question, isArabic, cancellationToken),
            AiIntent.StudyGroups => await HandleStudyGroupsAsync(question, isArabic, cancellationToken),
            AiIntent.UniversityServices => await HandleUniversityServicesAsync(question, isArabic, cancellationToken),
            AiIntent.LostAndFound => await HandleLostAndFoundAsync(question, isArabic, cancellationToken),
            AiIntent.Marketplace => await HandleMarketplaceAsync(question, isArabic, cancellationToken),
            AiIntent.GeneralCampusOne => new AiChatResponse
            {
                Answer = isArabic
                    ? "أقدر أساعدك في معلومات اللوائح والوثائق الجامعية، والفعاليات، والإعلانات، والنوادي الطلابية، ومجموعات الدراسة، والخدمات الجامعية، والمفقودات، والماركت بليس على CampusOne."
                    : "I can help you with university documents, events, announcements, clubs, study groups, university services, lost & found, and marketplace items on CampusOne.",
                FoundRelevantInformation = false
            },
            _ => new AiChatResponse
            {
                Answer = isArabic
                    ? "أقدر أساعدك فقط في الأسئلة المتعلقة بالجامعة وأقسام منصة CampusOne."
                    : "I can only help with university-related questions and CampusOne features.",
                FoundRelevantInformation = false
            }
        };
    }

    private async Task<AiChatResponse> HandleEventsAsync(string question, bool isArabic, CancellationToken ct)
    {
        var items = await _context.Events
            .AsNoTracking()
            .OrderByDescending(e => e.Id)
            .Take(25)
            .ToListAsync(ct);

        var matched = FilterByKeywords(items, question, e =>
            $"{GetProp(e, "Title", "Name")} {GetProp(e, "Location", "Venue")} {GetProp(e, "Description", "Summary")}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "فعاليات" : "events", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك الفعاليات الجامعية المتاحة:\n"
            : "Here are the campus events:\n");

        foreach (var e in matched.Take(6))
        {
            var title = GetProp(e, "Title", "Name") ?? (isArabic ? "فعالية بدون عنوان" : "Untitled Event");
            var loc = GetProp(e, "Location", "Venue") ?? (isArabic ? "الحرم الجامعي" : "Campus");
            var desc = GetProp(e, "Description", "Summary") ?? "";
            sb.AppendLine($"- **{title}** — {loc}{(string.IsNullOrWhiteSpace(desc) ? "" : $": {desc}")}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleAnnouncementsAsync(string question, bool isArabic, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var items = await _context.Announcements
            .AsNoTracking()
            .Where(a => a.PublishedAtUtc <= now && (a.ExpiresAtUtc == null || a.ExpiresAtUtc > now))
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAtUtc)
            .Take(25)
            .ToListAsync(ct);

        var matched = FilterByKeywords(items, question, a => $"{a.Title} {a.Content} {a.Category}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "إعلانات" : "announcements", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك أحدث الإعلانات الجامعية:\n"
            : "Here are the latest announcements:\n");

        foreach (var a in matched.Take(6))
        {
            var pin = a.IsPinned ? (isArabic ? "[مثبت] " : "[Pinned] ") : "";
            sb.AppendLine($"- {pin}**{a.Title}** ({a.PublishedAtUtc:MMM dd, yyyy}): {a.Content}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleClubsAsync(string question, bool isArabic, CancellationToken ct)
    {
        var items = await _context.Clubs
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Take(25)
            .ToListAsync(ct);

        var matched = FilterByKeywords(items, question, c =>
            $"{c.Name} {c.Category} {c.Description} {c.MeetingInfo}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "نوادي طلابية نشطة" : "active clubs", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك النوادي الطلابية النشطة:\n"
            : "Here are the active student clubs:\n");

        foreach (var c in matched.Take(8))
        {
            var meeting = string.IsNullOrWhiteSpace(c.MeetingInfo) ? "" : $" | {c.MeetingInfo}";
            sb.AppendLine($"- **{c.Name}** ({c.Category}{meeting}): {c.Description}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleStudyGroupsAsync(string question, bool isArabic, CancellationToken ct)
    {
        var items = await _context.StudyGroups
            .AsNoTracking()
            .OrderByDescending(g => g.Id)
            .Take(25)
            .ToListAsync(ct);

        var matched = FilterByKeywords(items, question, g =>
            $"{GetProp(g, "Title", "Topic", "GroupName", "Name")} {GetProp(g, "CourseName", "CourseCode", "Course", "Subject")} {GetProp(g, "Description", "Details")}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "مجموعات دراسة" : "study groups", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك مجموعات الدراسة المتاحة:\n"
            : "Here are available study groups:\n");

        foreach (var g in matched.Take(8))
        {
            var name = GetProp(g, "Title", "Topic", "GroupName", "Name") ?? (isArabic ? $"مجموعة #{g.Id}" : $"Study Group #{g.Id}");
            var course = GetProp(g, "CourseName", "CourseCode", "Course", "Subject") ?? (isArabic ? "عام" : "General");
            var desc = GetProp(g, "Description", "Details") ?? "";
            sb.AppendLine($"- **{name}** ({course}){(string.IsNullOrWhiteSpace(desc) ? "" : $": {desc}")}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleUniversityServicesAsync(string question, bool isArabic, CancellationToken ct)
    {
        var items = await _context.ServiceItems
            .AsNoTracking()
            .Include(s => s.Category)
            .Take(25)
            .ToListAsync(ct);

        var matched = FilterByKeywords(items, question, s =>
            $"{s.Name} {s.Category?.Name} {s.Description}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "خدمات جامعية" : "university services", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك الخدمات الجامعية المتاحة:\n"
            : "Here are available university services:\n");

        foreach (var s in matched.Take(8))
        {
            var cat = s.Category?.Name ?? (isArabic ? "عام" : "General");
            sb.AppendLine($"- **{s.Name}** [{cat}]: {s.Description}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleLostAndFoundAsync(string question, bool isArabic, CancellationToken ct)
    {
        var items = await _context.LostAndFoundItems
            .AsNoTracking()
            .Where(x => x.Status != LostAndFoundStatus.Resolved)
            .OrderByDescending(x => x.Id)
            .Take(25)
            .ToListAsync(ct);

        var matched = FilterByKeywords(items, question, x =>
            $"{x.Type} {x.Title} {x.Location} {x.Description}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "بلاغات مفقودات نشطة" : "active lost and found items", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك أحدث بلاغات المفقودات والموجودات النشطة:\n"
            : "Here are recent active Lost & Found reports:\n");

        foreach (var x in matched.Take(8))
        {
            var loc = x.Location ?? (isArabic ? "الحرم الجامعي" : "Campus");
            sb.AppendLine($"- [{x.Type}] **{x.Title}** — {loc} ({x.Status}): {x.Description}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleMarketplaceAsync(string question, bool isArabic, CancellationToken ct)
    {
        var rawItems = await _context.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .OrderByDescending(p => p.Id)
            .Take(50)
            .ToListAsync(ct);

        var items = rawItems
            .Where(p => !IsBoolPropTrue(p, "IsDeleted", "Deleted")
                        && !IsBoolPropFalse(p, "IsActive", "IsAvailable"))
            .ToList();

        var matched = FilterByKeywords(items, question, p =>
            $"{GetProp(p, "Name", "ProductName", "Title")} {p.Category?.Name} {GetProp(p, "Price")} {GetProp(p, "Description")}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "عروض في الماركت بليس" : "marketplace listings", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك أحدث المنتجات المعروضة في الماركت بليس:\n"
            : "Here are recent Marketplace items:\n");

        foreach (var p in matched.Take(8))
        {
            var name = GetProp(p, "Name", "ProductName", "Title") ?? (isArabic ? $"منتج #{p.Id}" : $"Product #{p.Id}");
            var cat = p.Category?.Name ?? (isArabic ? "عام" : "General");
            var price = GetProp(p, "Price") ?? "";
            var desc = GetProp(p, "Description") ?? "";
            var pricePart = string.IsNullOrWhiteSpace(price) ? "" : $" — {price}";
            sb.AppendLine($"- **{name}** [{cat}]{pricePart}{(string.IsNullOrWhiteSpace(desc) ? "" : $": {desc}")}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }

    private async Task<AiChatResponse> HandleLibraryAsync(string question, bool isArabic, CancellationToken ct)
    {
        var rawBooks = await _context.Books
            .AsNoTracking()
            .OrderByDescending(b => b.Id)
            .Take(50)
            .ToListAsync(ct);

        var activeRequests = await _context.BorrowRequests
            .AsNoTracking()
            .ToListAsync(ct);

        var borrowedBookIds = activeRequests
            .Where(r =>
            {
                var status = GetProp(r, "Status")?.ToLowerInvariant() ?? "";
                return status is "approved" or "borrowed" or "active" or "pickedup" or "pending";
            })
            .Select(r => GetProp(r, "BookId"))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToHashSet();

        var items = rawBooks
            .Where(b =>
            {
                if (IsBoolPropTrue(b, "IsDeleted", "Deleted", "IsBorrowed"))
                    return false;

                if (IsBoolPropFalse(b, "IsAvailable", "IsActive"))
                    return false;

                var availableCopiesStr = GetProp(b, "AvailableCopies", "AvailableCount", "Quantity");
                if (int.TryParse(availableCopiesStr, out var copies) && copies <= 0)
                    return false;

                var bookStatus = GetProp(b, "Status")?.ToLowerInvariant();
                if (bookStatus is "borrowed" or "unavailable")
                    return false;

                var bookId = GetProp(b, "Id");
                if (bookId != null && borrowedBookIds.Contains(bookId))
                    return false;

                return true;
            })
            .ToList();

        var matched = FilterByKeywords(items, question, b =>
            $"{GetProp(b, "Title", "Name")} {GetProp(b, "Author")} {GetProp(b, "Description")}");

        if (matched.Count == 0)
            return NoDataResponse(isArabic ? "كتب متاحة للاستعارة في المكتبة" : "available books in the library", isArabic);

        var sb = new StringBuilder(isArabic
            ? "إليك الكتب المتاحة للاستعارة في المكتبة:\n"
            : "Here are books available in the library:\n");

        foreach (var b in matched.Take(8))
        {
            var title = GetProp(b, "Title", "Name") ?? (isArabic ? $"كتاب #{b.Id}" : $"Book #{b.Id}");
            var author = GetProp(b, "Author");
            var desc = GetProp(b, "Description") ?? "";
            var authorPart = string.IsNullOrWhiteSpace(author) ? "" : $" ({author})";
            sb.AppendLine($"- **{title}**{authorPart}{(string.IsNullOrWhiteSpace(desc) ? "" : $": {desc}")}");
        }

        return new AiChatResponse { Answer = sb.ToString().Trim(), FoundRelevantInformation = true };
    }
    private static List<T> FilterByKeywords<T>(List<T> items, string question, Func<T, string?> textSelector)
    {
        if (items.Count == 0) return items;

        var keywords = Regex.Matches(question.ToLowerInvariant(), @"[\p{L}\p{N}_-]+")
            .Select(m => m.Value.Trim())
            .Where(w => w.Length >= 2 && !StopWords.Contains(w))
            .Distinct()
            .ToList();

        if (keywords.Count == 0) return items;

        var filtered = items
            .Where(item =>
            {
                var hay = (textSelector(item) ?? string.Empty).ToLowerInvariant();
                return keywords.Any(k => hay.Contains(k));
            })
            .ToList();

        return filtered.Count > 0 ? filtered : items;
    }

    private static bool IsArabic(string text) =>
        Regex.IsMatch(text, @"[\u0600-\u06FF]");

    private static string? GetProp(object obj, params string[] names)
    {
        var type = obj.GetType();
        foreach (var name in names)
        {
            var prop = type.GetProperty(name);
            if (prop != null)
            {
                var val = prop.GetValue(obj);
                if (val != null && !string.IsNullOrWhiteSpace(val.ToString()))
                    return val.ToString();
            }
        }
        return null;
    }

    private static bool IsBoolPropTrue(object obj, params string[] names)
    {
        var type = obj.GetType();
        foreach (var name in names)
        {
            var prop = type.GetProperty(name);
            if (prop != null && prop.PropertyType == typeof(bool))
            {
                if (prop.GetValue(obj) is true)
                    return true;
            }
        }
        return false;
    }

    private static bool IsBoolPropFalse(object obj, params string[] names)
    {
        var type = obj.GetType();
        foreach (var name in names)
        {
            var prop = type.GetProperty(name);
            if (prop != null && prop.PropertyType == typeof(bool))
            {
                if (prop.GetValue(obj) is false)
                    return true;
            }
        }
        return false;
    }

    private static AiChatResponse NoDataResponse(string section, bool isArabic)
    {
        return new AiChatResponse
        {
            Answer = isArabic
                ? $"لا توجد حالياً {section} متاحة في قاعدة البيانات."
                : $"There are currently no {section} available in the database.",
            FoundRelevantInformation = false
        };
    }
}