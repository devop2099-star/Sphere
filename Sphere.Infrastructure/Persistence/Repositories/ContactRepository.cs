using Npgsql;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using System.Diagnostics;

namespace Sphere.Infrastructure.Persistence.Repositories
{
    public class ContactRepository : IContactRepository
    {
        public async Task<List<Contact>> ObtenerContactosParaUsuarioAsync(long userId)
        {
           
            Debug.WriteLine($"? ContactRepository: Buscando contactos para el id_sph_user {userId}...");

            var contactos = new List<Contact>();
            const string query = @"
        SELECT 
            COALESCE(cn.nickname, cnr.name) AS nombre_mostrar,
            nx.id_user AS id_contacto
        FROM contacts.contacts_register_nx nx
        LEFT JOIN contacts.contacts_nickname cn 
            ON nx.id_sph_user = cn.id_sph_user 
            AND cn.id_contact_user = nx.id_user
        LEFT JOIN contacts.contacts_name_register cnr 
            ON nx.id_user = cnr.id_sph_user
        WHERE nx.id_sph_user = @id_sph_user AND nx.state = 1 

        UNION

        SELECT 
            COALESCE(cn.nickname, cnr.name) AS nombre_mostrar,
            sph.id_contact AS id_contacto
        FROM contacts.contacts_register_sph sph
        LEFT JOIN contacts.contacts_nickname cn 
            ON sph.id_sph_user = cn.id_sph_user 
            AND sph.id_contact = cn.id_contact_user
        LEFT JOIN contacts.contacts_name_register cnr 
            ON sph.id_contact = cnr.id_sph_user
        WHERE sph.id_sph_user = @id_sph_user AND sph.state = 1;
    ";
            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(query, conn);

                cmd.Parameters.AddWithValue("id_sph_user", userId);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    contactos.Add(new Contact
                    {
                        IdSphUser = reader.GetInt64(reader.GetOrdinal("id_contacto")),
                        Nombre = reader.IsDBNull(reader.GetOrdinal("nombre_mostrar")) ? "Contacto" : reader.GetString(reader.GetOrdinal("nombre_mostrar")),
                        Apodo = null, 
                        ImagenRuta = "Assets/Img/contacto2.jpg",
                        EsFavorito = false
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL OBTENER CONTACTOS: {ex.Message}");
                throw;
            }
            return contactos;
        }

        public async Task<long?> ObtenerIdSphUserDesdeIdUserAsync(long idUser)
        {
            const string query = "SELECT id_sph_user FROM credentials.sphere_users WHERE id_user = @id_user LIMIT 1;";
            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(query, conn);
                cmd.Parameters.AddWithValue("id_user", idUser);
                var result = await cmd.ExecuteScalarAsync();
                return result is null or DBNull ? null : Convert.ToInt64(result);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR al convertir id_user a id_sph_user: {ex.Message}");
                return null;
            }
        }

        public async Task<long?> BuscarIdPorTelefonoAsync(string numeroTelefono)
        {
            const string query = @"
            SELECT id_sph_user 
            FROM credentials.sphere_users
            WHERE phone = @numeroTelefono
            LIMIT 1;";

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(query, conn);
                cmd.Parameters.AddWithValue("numeroTelefono", numeroTelefono.Trim());
                var result = await cmd.ExecuteScalarAsync();
                return result is null or DBNull ? null : Convert.ToInt64(result);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL BUSCAR USUARIO POR TELÉFONO: {ex.Message}");
                return null;
            }
        }

        public async Task GuardarApodoAsync(long idUsuarioActual, long idContacto, string apodo)
        {
            const string query = @"
                INSERT INTO contacts.contacts_nickname (id_sph_user, id_contact_user, nickname, register, state)
                VALUES (@id_usuario_actual, @id_contacto, @apodo, NOW(), 1)
                ON CONFLICT (id_sph_user, id_contact_user) DO UPDATE SET
                    nickname = EXCLUDED.nickname,
                    register = NOW();";

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(query, conn);
                cmd.Parameters.AddWithValue("id_usuario_actual", idUsuarioActual);
                cmd.Parameters.AddWithValue("id_contacto", idContacto);
                cmd.Parameters.AddWithValue("apodo", apodo);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL GUARDAR APODO: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> EsContactoAgregadoAsync(long idUsuarioActual, long idContacto)
        {
            const string query = @"
            SELECT EXISTS (
                SELECT 1 
                FROM contacts.contacts_register_sph 
                WHERE id_sph_user = @id_usuario_actual AND id_contact = @id_contacto AND state = 1
                
                UNION ALL

                SELECT 1 
                FROM contacts.contacts_register_nx 
                WHERE id_sph_user = @id_usuario_actual AND id_user = @id_contacto AND state = 1
            );";
            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(query, conn);
                cmd.Parameters.AddWithValue("id_usuario_actual", idUsuarioActual);
                cmd.Parameters.AddWithValue("id_contacto", idContacto);
                return (bool)await cmd.ExecuteScalarAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL VERIFICAR CONTACTO AGREGADO: {ex.Message}");
                return true;
            }
        }

        public async Task RegistrarContactoConApodoAsync(long idUsuarioActual, long idNuevoContacto, string apodo)
        {
            bool yaExisteEnNameRegister = await ExisteEnNameRegisterAsync(idNuevoContacto);

            if (yaExisteEnNameRegister)
            {
                Debug.WriteLine($"[ContactRepository] El contacto {idNuevoContacto} ya existe en name_register. Solo se guardará el apodo.");
                await GuardarApodoAsync(idUsuarioActual, idNuevoContacto, apodo);
            }
            else
            {
                Debug.WriteLine($"[ContactRepository] El contacto {idNuevoContacto} no existe en name_register. Se registrará en sph y se guardará el apodo.");
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var transaction = await conn.BeginTransactionAsync();
                try
                {
                    const string registerQuery = @"
                    INSERT INTO contacts.contacts_register_sph (id_sph_user, id_contact, register, state)
                    VALUES (@id_usuario_actual, @id_nuevo_contacto, NOW(), 1);";

                    using (var cmdRegister = new NpgsqlCommand(registerQuery, conn) { Transaction = transaction })
                    {
                        cmdRegister.Parameters.AddWithValue("id_usuario_actual", idUsuarioActual);
                        cmdRegister.Parameters.AddWithValue("id_nuevo_contacto", idNuevoContacto);
                        await cmdRegister.ExecuteNonQueryAsync();
                    }

                    await GuardarApodoAsync(idUsuarioActual, idNuevoContacto, apodo);
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    Debug.WriteLine($"!!! ERROR AL REGISTRAR NUEVO CONTACTO: {ex.Message}");
                    throw;
                }
            }
        }

        public async Task<long> CrearYRegistrarContactoDesdeNumeroAsync(long idUsuarioActual, string numeroTelefono, string apodo)
        {
            using var conn = ConexionBD.ObtenerConexionSphere();
            await conn.OpenAsync();
            using var transaction = await conn.BeginTransactionAsync();
            try
            {
                const string createUserQuery = @"
                INSERT INTO credentials.sphere_users (phone, creation_reg, state)
                VALUES (@phone, NOW(), 1)
                RETURNING id_sph_user;";

                long nuevoContactoId;
                using (var cmdCreate = new NpgsqlCommand(createUserQuery, conn) { Transaction = transaction })
                {
                    cmdCreate.Parameters.AddWithValue("phone", numeroTelefono);
                    nuevoContactoId = (long)await cmdCreate.ExecuteScalarAsync();
                }

                const string registerQuery = @"
                INSERT INTO contacts.contacts_register_sph (id_sph_user, id_contact, register, state)
                VALUES (@id_usuario_actual, @id_nuevo_contacto, NOW(), 1);";

                using (var cmdRegister = new NpgsqlCommand(registerQuery, conn) { Transaction = transaction })
                {
                    cmdRegister.Parameters.AddWithValue("id_usuario_actual", idUsuarioActual);
                    cmdRegister.Parameters.AddWithValue("id_nuevo_contacto", nuevoContactoId);
                    await cmdRegister.ExecuteNonQueryAsync();
                }

                await GuardarApodoAsync(idUsuarioActual, nuevoContactoId, apodo);
                await transaction.CommitAsync();
                return nuevoContactoId;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Debug.WriteLine($"!!! ERROR AL CREAR Y REGISTRAR CONTACTO: {ex.Message}");
                throw;
            }
        }

        public async Task<bool> ExisteEnNameRegisterAsync(long idSphUser)
        {
            const string query = "SELECT EXISTS (SELECT 1 FROM contacts.contacts_name_register WHERE id_sph_user = @id_sph_user);";
            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(query, conn);
                cmd.Parameters.AddWithValue("id_sph_user", idSphUser);
                return (bool)await cmd.ExecuteScalarAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL VERIFICAR EN contacts_name_register: {ex.Message}");
                return false;
            }
        }
    }
}


