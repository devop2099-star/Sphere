namespace Sphere.Core.Entities
{
    public class GroupInfoModel
    {
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string ImagenRuta { get; set; } = string.Empty;
        public List<GroupMemberModel> Integrantes { get; set; }

        public GroupInfoModel()
        {
            Integrantes = new List<GroupMemberModel>();
        }
    }
}
