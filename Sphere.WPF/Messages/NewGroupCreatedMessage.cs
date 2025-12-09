using Sphere.Core.Entities;

namespace Sphere.WPF.Messages
{
    public class NewGroupCreatedMessage
    {
        public ChatPreviewModel NewGroup { get; }
        public NewGroupCreatedMessage(ChatPreviewModel newGroup) => NewGroup = newGroup;
    }
}
