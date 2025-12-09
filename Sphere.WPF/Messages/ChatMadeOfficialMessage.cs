using Sphere.Core.Entities;

namespace Sphere.WPF.Messages
{
    public class ChatMadeOfficialMessage
    {
        public ChatPreviewModel NewlyOfficialChat { get; }

        public ChatMadeOfficialMessage(ChatPreviewModel chat)
        {
            NewlyOfficialChat = chat;
        }
    }
}
