using MySqlConnector;
using Sphere.Infrastructure.Persistence;
using Sphere.Core.Entities;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Sphere.Infrastructure.Persistence
{
    public class FiltroDataService
    {
        private MySqlConnection GetConnection() => ConexionBD.ObtenerConexionNxEcosymtem();

        #region Métodos para Cargar ComboBoxes
        public async Task<List<OpcionCombo>> ObtenerDepartamentosAsync()
        {
            var departamentos = new List<OpcionCombo>();
            try
            {
                string query = "SELECT id_bnsdpt, name_department FROM business_department WHERE state = 1;";
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new MySqlCommand(query, conn))
                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            departamentos.Add(new OpcionCombo
                            {
                                Id = reader.GetInt32("id_bnsdpt"),
                                Nombre = reader.GetString("name_department")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // MessageBox removed for Clean Architecture
            }
            return departamentos;
        }

        public async Task<List<OpcionCombo>> ObtenerAreasAsync(int? idDepartamento)
        {
            var areas = new List<OpcionCombo>();
            try
            {
                string query = "SELECT id_bnsarea, name_area FROM business_area WHERE state = 1";
                if (idDepartamento.HasValue)
                {
                    query += " AND id_bnsdpt = @idDepartamento";
                }
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        if (idDepartamento.HasValue)
                        {
                            cmd.Parameters.AddWithValue("@idDepartamento", idDepartamento.Value);
                        }
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                areas.Add(new OpcionCombo
                                {
                                    Id = reader.GetInt32("id_bnsarea"),
                                    Nombre = reader.GetString("name_area")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // MessageBox removed for Clean Architecture
            }
            return areas;
        }

        public async Task<List<OpcionCombo>> ObtenerSubAreasAsync(int idArea)
        {
            var subAreas = new List<OpcionCombo>();
            try
            {
                string query = "SELECT id_bnsbar, name_subarea FROM business_subarea WHERE state = 1 AND id_bnsarea = @idArea;";
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@idArea", idArea);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                subAreas.Add(new OpcionCombo
                                {
                                    Id = reader.GetInt32("id_bnsbar"),
                                    Nombre = reader.GetString("name_subarea")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // MessageBox removed for Clean Architecture
            }
            return subAreas;
        }

        public async Task<List<OpcionCombo>> ObtenerCargosAsync(int idSubArea)
        {
            var cargos = new List<OpcionCombo>();
            try
            {
                string query = "SELECT id_bnscharge, name_charge FROM business_charge WHERE state = 1 AND id_bnsbar = @idSubArea;";
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@idSubArea", idSubArea);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                cargos.Add(new OpcionCombo
                                {
                                    Id = reader.GetInt32("id_bnscharge"),
                                    Nombre = reader.GetString("name_charge")
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // MessageBox removed for Clean Architecture
            }
            return cargos;
        }
        #endregion

        public async Task<List<ResultadoBusqueda>> BuscarContactosAsync(
            OpcionCombo depto, OpcionCombo area, OpcionCombo subarea, OpcionCombo cargo, string nombre)
        {
            var resultados = new List<ResultadoBusqueda>();
            var parameters = new List<MySqlParameter>();
            var queryBuilder = new StringBuilder(@"
            SELECT 
                md.id_user, 
                md.fullname, 
                CONCAT(SUBSTRING_INDEX(md.name, ' ', 1), ' ', md.paternal_surname) AS nombre_apellido,
                ba.name_area 
            FROM mother_data md
            JOIN relational_database rd ON md.id_user = rd.id_user
            JOIN business_information bi ON rd.id_bsninfo = bi.id_bsninfo
            LEFT JOIN business_area ba ON bi.id_bnsarea = ba.id_bnsarea 
            WHERE md.state = 1 
              AND rd.state = 1 
              AND bi.state = 1");

            if (depto != null)
            {
                queryBuilder.Append(" AND bi.id_bnsdpt = @IdDepto");
                parameters.Add(new MySqlParameter("@IdDepto", depto.Id));
            }
            if (area != null)
            {
                queryBuilder.Append(" AND bi.id_bnsarea = @IdArea");
                parameters.Add(new MySqlParameter("@IdArea", area.Id));
            }
            if (subarea != null)
            {
                queryBuilder.Append(" AND bi.id_bnsbar = @IdSubArea");
                parameters.Add(new MySqlParameter("@IdSubArea", subarea.Id));
            }
            if (cargo != null)
            {
                queryBuilder.Append(" AND bi.id_bnscharge = @IdCargo");
                parameters.Add(new MySqlParameter("@IdCargo", cargo.Id));
            }
            if (!string.IsNullOrWhiteSpace(nombre))
            {
                queryBuilder.Append(" AND md.fullname LIKE @Nombre");
                parameters.Add(new MySqlParameter("@Nombre", $"%{nombre}%"));
            }
            try
            {
                using (var conn = GetConnection())
                {
                    await conn.OpenAsync();
                    using (var cmd = new MySqlCommand(queryBuilder.ToString(), conn))
                    {
                        cmd.Parameters.AddRange(parameters.ToArray());
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            int idUserOrdinal = reader.GetOrdinal("id_user");
                            int nombreApellidoOrdinal = reader.GetOrdinal("nombre_apellido");
                            int nameAreaOrdinal = reader.GetOrdinal("name_area");

                            while (await reader.ReadAsync())
                            {
                                resultados.Add(new ResultadoBusqueda
                                {
                                    IdUser = reader.GetInt32(idUserOrdinal),

                                    NombreCompleto = reader.IsDBNull(nombreApellidoOrdinal)
                                                     ? "Nombre no disponible"
                                                     : reader.GetString(nombreApellidoOrdinal),

                                    Nombre = reader.IsDBNull(nombreApellidoOrdinal)
                                             ? "Nombre no disponible"
                                             : reader.GetString(nombreApellidoOrdinal),

                                    NombreArea = reader.IsDBNull(nameAreaOrdinal)
                                                 ? "Sin Área"
                                                 : reader.GetString(nameAreaOrdinal)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // MessageBox removed for Clean Architecture
            }
            return resultados;
        }

    }
}


