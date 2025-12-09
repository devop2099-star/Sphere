using Microsoft.Extensions.Configuration; 
using MySqlConnector;            
using Npgsql;
using System.Diagnostics;

namespace Sphere.Infrastructure.Persistence
{
    public static class ConexionBD
    {
        private static IConfiguration _config;

        static ConexionBD()
        {
            try
            {
                _config = new ConfigurationBuilder()
                    .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
                    .AddJsonFile("Connections/appsettings.json", optional: false, reloadOnChange: true)
                    .Build();
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error al cargar configuración: " + ex.Message);
                throw;
            }
        }

        public static MySqlConnection ObtenerConexionUsuarios()
        {
            string connStr = _config.GetConnectionString("BD_Credentials");
            return new MySqlConnection(connStr);
        }

        public static MySqlConnection ObtenerConexionPlanillaGSI()
        {
            string connStr = _config.GetConnectionString("BD_Planilla");
            return new MySqlConnection(connStr);
        }

        public static NpgsqlConnection ObtenerConexionHuellero()
        {
            string connStr = _config.GetConnectionString("BD_Huellero");
            return new NpgsqlConnection(connStr);
        }

        public static NpgsqlConnection ObtenerConexionSphere()
        {
            string connStr = _config.GetConnectionString("BD_ChatSphere");
            if (string.IsNullOrEmpty(connStr))
            {
                throw new InvalidOperationException("La cadena de conexión 'BD_ChatSphere' no se encontró en appsettings.json.");
            }
            return new NpgsqlConnection(connStr);
        }

        public static MySqlConnection ObtenerConexionNxEcosymtem()
        {
            string connStr = _config.GetConnectionString("BD_NexusEcosystem");
            if (string.IsNullOrEmpty(connStr))
            {
                throw new InvalidOperationException("La cadena de conexión 'BD_NexusEcosystem' no se encontró en appsettings.json.");
            }
            return new MySqlConnection(connStr);
        }
    }
}


