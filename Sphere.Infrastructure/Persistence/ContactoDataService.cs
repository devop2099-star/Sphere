using Npgsql;
using Sphere.Core.Entities;
using System.Diagnostics;

namespace Sphere.Infrastructure.Persistence
{
    public class ContactoDataService
    {
        private NpgsqlConnection GetConnection() => ConexionBD.ObtenerConexionSphere();
        public async Task<long?> ObtenerIdSphUserAsync(int idUser)
        {
            long? idSphUser = null;
            string query = "SELECT id_sph_user FROM credentials.sphere_users WHERE id_user = @idUser AND state = 1;";
            try
            {
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@idUser", idUser);
                        var result = await cmd.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            idSphUser = Convert.ToInt64(result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Write($"Error al verificar usuario Sphere: {ex.Message}");
            }
            return idSphUser;
        }

        public async Task<List<ContactoAsignable>> ObtenerContactosAsignadosAsync(long idSphUserPrincipal)
        {
            var contactosAsignados = new List<ContactoAsignable>();
            string query = @"
        SELECT 
            su.id_user, 
            cnr.name AS nombre_completo,
            nx.id_user AS id_sph_user_asignado
        FROM 
            contacts.contacts_register_nx AS nx
        JOIN 
            contacts.contacts_name_register AS cnr ON nx.id_user = cnr.id_sph_user
        JOIN 
            credentials.sphere_users AS su ON nx.id_user = su.id_sph_user
        WHERE 
            nx.id_sph_user = @idSphUserPrincipal 
            AND nx.state = 1 
            AND cnr.state = 1;";

            try
            {
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new NpgsqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@idSphUserPrincipal", idSphUserPrincipal);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                contactosAsignados.Add(new ContactoAsignable
                                {
                                    IdUser = reader.GetInt32(reader.GetOrdinal("id_user")),
                                    NombreCompleto = reader.GetString(reader.GetOrdinal("nombre_completo")),
                                    IdSphUser = reader.GetInt64(reader.GetOrdinal("id_sph_user_asignado")),
                                    IsAssigned = true
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Write($"Error al obtener contactos previamente asignados: {ex.Message}");
            }
            return contactosAsignados;
        }

        public async Task<bool> AsignarContactosAsync(long idSphUserPrincipal, List<ContactoAsignable> contactosAAsignar)
        {
            if (!contactosAAsignar.Any())
            {
                Debug.Write("?? La lista de contactos está vacía.");
                return false;
            }

            using (var conn = GetConnection())
            {
                await conn.OpenAsync();
                using (var transaction = await conn.BeginTransactionAsync())
                {
                    try
                    {
                        bool huboInsercion = false;

                        foreach (var contacto in contactosAAsignar)
                        {
                            if (!contacto.IdSphUser.HasValue)
                            {
                                Debug.Write($"? Contacto sin IdSphUser: {contacto.NombreCompleto} (IdUser={contacto.IdUser})");
                                continue;
                            }

                            Debug.Write($"?? Procesando contacto: {contacto.NombreCompleto} " +
                                            $"(IdUser={contacto.IdUser}, IdSphUser={contacto.IdSphUser})");

                            var cmdCheck = new NpgsqlCommand(
                                @"SELECT COUNT(*) 
                          FROM contacts.contacts_name_register 
                          WHERE id_sph_user = @id_sph_user;", conn, transaction);
                            cmdCheck.Parameters.AddWithValue("@id_sph_user", contacto.IdSphUser.Value);

                            var count = (long)await cmdCheck.ExecuteScalarAsync();
                            Debug.Write($"?? Count en contacts_name_register para IdSphUser={contacto.IdSphUser}: {count}");

                            if (count == 0)
                            {
                                var cmdNameRegister = new NpgsqlCommand(
                                    @"INSERT INTO contacts.contacts_name_register 
                              (id_sph_user, name, register, state) 
                              VALUES (@id_sph_user, @name, @register, 1);", conn, transaction);
                                cmdNameRegister.Parameters.AddWithValue("@id_sph_user", contacto.IdSphUser.Value);
                                cmdNameRegister.Parameters.AddWithValue("@name", contacto.NombreCompleto);
                                cmdNameRegister.Parameters.AddWithValue("@register", DateTime.Now);

                                var rows = await cmdNameRegister.ExecuteNonQueryAsync();
                                Debug.Write($"? Insertado en contacts_name_register ({rows} fila(s))");
                                huboInsercion = true;
                            }
                            else
                            {
                                Debug.Write($"?? Contacto YA existe en contacts_name_register ? No se insertó.");
                            }

                            var cmdRegisterNx = new NpgsqlCommand(
                                @"INSERT INTO contacts.contacts_register_nx 
                          (id_sph_user, id_user, register, state) 
                          VALUES (@id_sph_user_principal, @id_user_asignado, @register, 1);", conn, transaction);
                            cmdRegisterNx.Parameters.AddWithValue("@id_sph_user_principal", idSphUserPrincipal);
                            cmdRegisterNx.Parameters.AddWithValue("@id_user_asignado", contacto.IdSphUser.Value);
                            cmdRegisterNx.Parameters.AddWithValue("@register", DateTime.Now);

                            var rowsNx = await cmdRegisterNx.ExecuteNonQueryAsync();
                            Debug.Write($"? Insertado en contacts_register_nx ({rowsNx} fila(s))");
                            huboInsercion = true;
                        }

                        await transaction.CommitAsync();

                        if (huboInsercion)
                        {
                            Debug.Write("Contactos asignados con éxito.");
                        }
                        else
                        {
                            Debug.Write("No se insertó ningún contacto nuevo (todos ya existían).");
                        }

                        return true;
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        Debug.Write($"Error en la transacción al asignar contactos: {ex.Message}");
                        return false;
                    }
                }
            }
        }

        public async Task<bool> CambiarEstadoAsignacionAsync(long idSphUserPrincipal, ContactoAsignable contactoAsignado, int nuevoEstado)
        {
            if (contactoAsignado.IdSphUser == null) return false;
            long idSphUserAsignado = contactoAsignado.IdSphUser.Value;

            using (var conn = GetConnection())
            {
                await conn.OpenAsync();
                using (var transaction = await conn.BeginTransactionAsync())
                {
                    try
                    {
                        if (nuevoEstado == 1)
                        {
                            var cmdCheckName = new NpgsqlCommand(
                                "SELECT COUNT(*) FROM contacts.contacts_name_register WHERE id_sph_user = @id_sph_user", conn, transaction);
                            cmdCheckName.Parameters.AddWithValue("@id_sph_user", idSphUserAsignado);

                            if ((long)await cmdCheckName.ExecuteScalarAsync() == 0)
                            {
                                var cmdNameRegister = new NpgsqlCommand(
                                    @"INSERT INTO contacts.contacts_name_register (id_sph_user, name, register, state) 
                              VALUES (@id_sph_user, @name, @register, 1);", conn, transaction);
                                cmdNameRegister.Parameters.AddWithValue("@id_sph_user", idSphUserAsignado);
                                cmdNameRegister.Parameters.AddWithValue("@name", contactoAsignado.NombreCompleto);
                                cmdNameRegister.Parameters.AddWithValue("@register", DateTime.Now);
                                await cmdNameRegister.ExecuteNonQueryAsync();
                                Debug.Write($"? Insertado en contacts_name_register para {contactoAsignado.NombreCompleto}");
                            }
                        }
                        var checkCmd = new NpgsqlCommand(
                            "SELECT COUNT(*) FROM contacts.contacts_register_nx WHERE id_sph_user = @idSphUserPrincipal AND id_user = @idSphUserAsignado", conn, transaction);
                        checkCmd.Parameters.AddWithValue("@idSphUserPrincipal", idSphUserPrincipal);
                        checkCmd.Parameters.AddWithValue("@idSphUserAsignado", idSphUserAsignado);

                        NpgsqlCommand cmd;
                        if ((long)await checkCmd.ExecuteScalarAsync() > 0)
                        {
                            cmd = new NpgsqlCommand(
                                @"UPDATE contacts.contacts_register_nx 
                          SET state = @nuevoEstado, register = @register 
                          WHERE id_sph_user = @idSphUserPrincipal AND id_user = @idSphUserAsignado", conn, transaction);
                        }
                        else
                        {
                            cmd = new NpgsqlCommand(
                                @"INSERT INTO contacts.contacts_register_nx (id_sph_user, id_user, state, register) 
                          VALUES (@idSphUserPrincipal, @idSphUserAsignado, @nuevoEstado, @register)", conn, transaction);
                        }

                        cmd.Parameters.AddWithValue("@idSphUserPrincipal", idSphUserPrincipal);
                        cmd.Parameters.AddWithValue("@idSphUserAsignado", idSphUserAsignado);
                        cmd.Parameters.AddWithValue("@nuevoEstado", nuevoEstado);
                        cmd.Parameters.AddWithValue("@register", DateTime.Now);
                        await cmd.ExecuteNonQueryAsync();

                        await transaction.CommitAsync();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        Debug.Write($"?? Error en transacción al cambiar estado: {ex.Message}");
                        return false;
                    }
                }
            }
        }
    }
}

