using Npgsql;
using Sphere.Infrastructure.Persistence;
using Sphere.Core.Entities;
using System.Diagnostics;

namespace Sphere.Infrastructure.Persistence
{
    public static class UserDataService
    {
        #region Métodos de Perfil (Alias e Info)
        public static async Task<(string Alias, string Info)> GetProfileInfoAsync(long userId)
        {
            string alias = string.Empty;
            string info = string.Empty;
            const string query = "SELECT alias, information FROM profile.user_information WHERE id_sph_user = @userId";

            try
            {
                using (var conexion = ConexionBD.ObtenerConexionSphere())
                {
                    await conexion.OpenAsync();
                    using (var command = new NpgsqlCommand(query, conexion))
                    {
                        command.Parameters.AddWithValue("@userId", userId);
                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                alias = reader.IsDBNull(0) ? string.Empty : reader.GetString(0);
                                info = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al obtener perfil de usuario: {ex.Message}");
            }
            return (alias, info);
        }

        public static async Task UpdateProfileAsync(long userId, string newAlias, string newInfo)
        {
            const string query = @"
                INSERT INTO profile.user_information (id_sph_user, alias, information, alias_register, information_register, state)
                VALUES (@userId, @alias, @info, @update_time, @update_time, 1)
                ON CONFLICT (id_sph_user) DO UPDATE SET
                    alias = EXCLUDED.alias,
                    information = EXCLUDED.information,
                    alias_register = CASE WHEN profile.user_information.alias IS DISTINCT FROM EXCLUDED.alias THEN EXCLUDED.alias_register ELSE profile.user_information.alias_register END,
                    information_register = CASE WHEN profile.user_information.information IS DISTINCT FROM EXCLUDED.information THEN EXCLUDED.information_register ELSE profile.user_information.information_register END;";
            try
            {
                using (var conexion = ConexionBD.ObtenerConexionSphere())
                {
                    await conexion.OpenAsync();
                    using (var command = new NpgsqlCommand(query, conexion))
                    {
                        command.Parameters.AddWithValue("@userId", userId);
                        command.Parameters.AddWithValue("@alias", newAlias ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@info", newInfo ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@update_time", DateTime.Now);
                        await command.ExecuteNonQueryAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al actualizar perfil de usuario: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Métodos para el Estado del Usuario

        public static async Task<List<UserStatus>> GetAllStatusTypesAsync()
        {
            var statusList = new List<UserStatus>();
            const string query = "SELECT id_sttyp, name, color_hex FROM profile.user_status_types WHERE state = 1 ORDER BY id_sttyp";

            try
            {
                using (var conexion = ConexionBD.ObtenerConexionSphere())
                {
                    await conexion.OpenAsync();
                    using (var command = new NpgsqlCommand(query, conexion))
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            statusList.Add(new UserStatus
                            {
                                IdSttyp = reader.GetInt64(0),
                                Name = reader.GetString(1),

                                ColorHex = reader.IsDBNull(2) ? "#808080" : "#" + reader.GetString(2)
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al obtener los tipos de estado: {ex.Message}");
            }
            return statusList;
        }

        public static async Task<long?> GetUserCurrentStatusIdAsync(long userId)
        {
            long? currentStatusId = null;
            const string query = @"SELECT id_sttyp FROM profile.user_status_sphere WHERE id_sph_user = @userId AND state = 1 ORDER BY register DESC LIMIT 1";

            try
            {
                using (var conexion = ConexionBD.ObtenerConexionSphere())
                {
                    await conexion.OpenAsync();
                    using (var command = new NpgsqlCommand(query, conexion))
                    {
                        command.Parameters.AddWithValue("@userId", userId);
                        var result = await command.ExecuteScalarAsync();
                        if (result != null && result != DBNull.Value)
                        {
                            currentStatusId = Convert.ToInt64(result);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al obtener el estado actual del usuario: {ex.Message}");
            }
            return currentStatusId;
        }

        public static async Task SetUserStatusAsync(long userId, long newStatusId)
        {
            const string deactivateQuery = "UPDATE profile.user_status_sphere SET state = 0 WHERE id_sph_user = @userId";

            const string insertQuery = "INSERT INTO profile.user_status_sphere (id_sph_user, id_sttyp, state) VALUES (@userId, @statusId, 1)";

            using (var conexion = ConexionBD.ObtenerConexionSphere())
            {
                await conexion.OpenAsync();
                using (var transaction = await conexion.BeginTransactionAsync())
                {
                    try
                    {
                        using (var deactivateCmd = new NpgsqlCommand(deactivateQuery, conexion, transaction))
                        {
                            deactivateCmd.Parameters.AddWithValue("@userId", userId);
                            await deactivateCmd.ExecuteNonQueryAsync();
                        }

                        using (var insertCmd = new NpgsqlCommand(insertQuery, conexion, transaction))
                        {
                            insertCmd.Parameters.AddWithValue("@userId", userId);
                            insertCmd.Parameters.AddWithValue("@statusId", newStatusId);
                            await insertCmd.ExecuteNonQueryAsync();
                        }

                        await transaction.CommitAsync();
                    }
                    catch (Exception ex)
                    {
                        await transaction.RollbackAsync();
                        Debug.WriteLine($"Error en la transacción de estado: {ex.Message}");
                        throw; 
                    }
                }
            }
        }
        #endregion
    }
}

