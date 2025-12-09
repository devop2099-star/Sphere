namespace Sphere.Core.Entities
{
    public class OpcionCombo
    {
        public int Id { get; set; }
        public string Nombre { get; set; }

        public override bool Equals(object obj)
        {
            return obj is OpcionCombo other && this.Id == other.Id;
        }

        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }

        public override string ToString() => Nombre;
    }
}
