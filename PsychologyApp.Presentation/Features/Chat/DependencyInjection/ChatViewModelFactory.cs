using PsychologyApp.Application.Chat;
using PsychologyApp.Application.Conversation;
using PsychologyApp.Application.Practice;
using PsychologyApp.Presentation.Pages.Chat.ChatInfo;
using PsychologyApp.Presentation.Pages.Chat.ChatList;
using PsychologyApp.Presentation.Pages.Chat.Companion;
using PsychologyApp.Presentation.Pages.Chat.Conversation;
using PsychologyApp.Presentation.Shared.Navigation;
using PsychologyApp.Presentation.Shared.Services.Dialogs;

namespace PsychologyApp.Presentation.Features.Chat.DependencyInjection;

public interface IChatViewModelFactory
{
    ChatViewModel CreateConversation(long? sessionId, INavigation navigation, string? topic = null, string? opener = null, PsychologyApp.Application.Chat.CompanionInput.ThoughtRecord? thoughtRecord = null);

    ChatListViewModel CreateList(INavigation navigation);

    CompanionProfileViewModel CreateProfile(INavigation navigation);

    ChatInfoViewModel CreateInfo(long sessionId, INavigation navigation);
}

public sealed class ChatViewModelFactory(
    IChatService chat,
    ICrisisDetector crisisDetector,
    IChatLanguageProvider language,
    IDialogService dialogs,
    TimeProvider time,
    Func<NavigationContext, INavigationService> navigationServiceFactory,
    ITechniqueCatalogService? techniqueCatalog = null) : IChatViewModelFactory
{
    public ChatViewModel CreateConversation(long? sessionId, INavigation navigation, string? topic = null, string? opener = null, PsychologyApp.Application.Chat.CompanionInput.ThoughtRecord? thoughtRecord = null) =>
        new(chat, Resolve(navigation), language, time, sessionId, dialogs, crisisDetector, topic, opener, thoughtRecord);

    public ChatListViewModel CreateList(INavigation navigation) =>
        new(chat, Resolve(navigation), language, dialogs, time);

    public CompanionProfileViewModel CreateProfile(INavigation navigation) =>
        new(chat, Resolve(navigation), dialogs);

    public ChatInfoViewModel CreateInfo(long sessionId, INavigation navigation) =>
        new(chat, Resolve(navigation), language, dialogs, time, sessionId, techniqueCatalog);

    private INavigationService Resolve(INavigation navigation) =>
        navigationServiceFactory(NavigationContext.From(navigation));
}
