using CommunityToolkit.Mvvm.Messaging.Messages;

namespace Sphere.WPF.Messages
{
    public class OpenImage : ValueChangedMessage<string>
    {
        public OpenImage(string value) : base(value)
        {
        }
    }
}
