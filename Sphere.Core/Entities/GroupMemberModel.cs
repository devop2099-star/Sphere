namespace Sphere.Core.Entities
{
    public class GroupMemberModel
    {
        public long IdSphUser { get; set; }
        public string NombreMostrado { get; set; } = string.Empty;
        public string? Nickname { get; set; }
        public string ImagenRuta { get; set; } = string.Empty;
        public bool EsAdmin { get; set; }
        public UserStatus? Status { get; set; }
    }
}
