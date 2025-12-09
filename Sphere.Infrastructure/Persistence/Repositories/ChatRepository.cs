using Npgsql;
using Sphere.Core.Entities;
using Sphere.Core.Interfaces.Repositories;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text;

namespace Sphere.Infrastructure.Persistence.Repositories
{
    public class ChatRepository : IChatRepository
    {
        private async Task<long?> EncontrarChatDirectoAsync(long userId1, long userId2, NpgsqlConnection conn)
        {
            const string sql = @"
                SELECT id_msgchtgp FROM (
                    SELECT id_msgchtgp, array_agg(id_sph_user ORDER BY id_sph_user) as participants
                    FROM chat.identifier_chat
                    GROUP BY id_msgchtgp
                ) AS chat_participants
                WHERE participants = ARRAY[@userId1, @userId2]::bigint[];";

            using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("userId1", Math.Min(userId1, userId2));
            cmd.Parameters.AddWithValue("userId2", Math.Max(userId1, userId2));

            var result = await cmd.ExecuteScalarAsync();
            return result is null or DBNull ? null : Convert.ToInt64(result);
        }

        private async Task<long> CrearChatDirectoAsync(long creadorId, long otroParticipanteId, int tipoChatId, NpgsqlConnection conn)
        {
            using var transaction = await conn.BeginTransactionAsync();
            try
            {
                const string groupSql = @"
                    INSERT INTO chat.message_chat_group (id_sph_user, register, state)
                    VALUES (@creadorId, NOW(), 1) RETURNING id_msgchtgp;";

                using var cmdGroup = new NpgsqlCommand(groupSql, conn) { Transaction = transaction };
                cmdGroup.Parameters.AddWithValue("creadorId", creadorId);
                var newChatGroupId = (long)await cmdGroup.ExecuteScalarAsync();


                const string identifierSql = @"
                INSERT INTO chat.identifier_chat (id_typcht, id_msgchtgp, id_sph_user, register, state)
                VALUES (@tipo_chat_id, @id_msgchtgp, @userId1, NOW(), 1),
                       (@tipo_chat_id, @id_msgchtgp, @userId2, NOW(), 1);";

                using var cmdIdentifier = new NpgsqlCommand(identifierSql, conn) { Transaction = transaction };
                cmdIdentifier.Parameters.AddWithValue("tipo_chat_id", tipoChatId);
                cmdIdentifier.Parameters.AddWithValue("id_msgchtgp", newChatGroupId);
                cmdIdentifier.Parameters.AddWithValue("userId1", creadorId);
                cmdIdentifier.Parameters.AddWithValue("userId2", otroParticipanteId);
                await cmdIdentifier.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
                return newChatGroupId;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Debug.WriteLine($"!!! ERROR AL CREAR CHAT DIRECTO: {ex.Message}");
                throw;
            }
        }

        public async Task AsegurarChatYGuardarMensajeAsync(ChatPreviewModel chat, MensajeModel mensaje, bool creadoPorMi)
        {
            string nombreRemitente = mensaje.EsPropio ? UserSession.UserName : chat.Nombre;
            Debug.WriteLine("---");
            Debug.WriteLine($"[NUEVO MENSAJE GUARDADO] Remitente: '{nombreRemitente}', Mensaje: '{mensaje.Content}'");
            Debug.WriteLine($"Chat ID: {chat.ChatId}, Tipo: {chat.TipoChat}");
            Debug.WriteLine("---");
            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                long chatGroupId = chat.ChatId;
                if (chatGroupId == 0)
                {
                    long currentUserId = UserSession.SphereUserId;
                    long contactUserId = chat.ContactoId;
                    if (contactUserId == 0) throw new InvalidOperationException("No se puede crear un chat sin un ContactoId válido.");

                    int tipoChatId = 2;
                    using (var cmdType = new NpgsqlCommand("SELECT id_typcht FROM chat.type_chat WHERE name = @typeName", conn))
                    {
                        cmdType.Parameters.AddWithValue("typeName", chat.TipoChat);
                        var result = await cmdType.ExecuteScalarAsync();
                        if (result != null)
                        {
                            tipoChatId = Convert.ToInt32(result);
                        }
                    }

                    long? existingGroupId = await EncontrarChatDirectoAsync(currentUserId, contactUserId, conn);
                    if (existingGroupId.HasValue)
                    {
                        chatGroupId = existingGroupId.Value;
                    }
                    else
                    {
                        chatGroupId = await CrearChatDirectoAsync(currentUserId, contactUserId, tipoChatId, conn);
                    }
                    chat.ChatId = chatGroupId;
                }

                long senderId = mensaje.EsPropio ? UserSession.SphereUserId : chat.ContactoId;

                const string messageSql = @"
                INSERT INTO chat.message_chat (id_msgchtgp, id_sph_user, message, id_typcnt, date, time, state)
                VALUES (@id_msgchtgp, @sent_by, @content, @id_typcnt, @date, @time, 1);";
                using var cmdMsg = new NpgsqlCommand(messageSql, conn);
                cmdMsg.Parameters.AddWithValue("id_msgchtgp", chatGroupId);
                cmdMsg.Parameters.AddWithValue("sent_by", senderId);
                cmdMsg.Parameters.AddWithValue("content", mensaje.Content ?? (object)DBNull.Value);
                cmdMsg.Parameters.AddWithValue("id_typcnt", mensaje.ContentTypeId);
                cmdMsg.Parameters.AddWithValue("date", mensaje.Hora.Date);
                cmdMsg.Parameters.AddWithValue("time", mensaje.Hora.TimeOfDay);
                await cmdMsg.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[AsegurarChatYGuardarMensajeAsync] *** ERROR ***: {ex.Message}");
            }
        }

        public async Task<List<ChatPreviewModel>> CargarChatsAsync()
        {
            var chats = new Dictionary<long, ChatPreviewModel>();
            long idSphUserActual = UserSession.SphereUserId;
            Debug.WriteLine($"ChatRepository: Usando id_sph_user de sesión {idSphUserActual}. Cargando chats...");

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();

                const string sqlChats = @"
                -- 1. OBTENER CHATS DIRECTOS
                SELECT
                    ic_me.id_msgchtgp,
                    ic_other.id_sph_user AS contact_id,
                    COALESCE(cn.nickname, cnr.name, 'Contacto ' || ic_other.id_sph_user) AS display_name,
                    tc.name AS chat_type_name,
                    CASE WHEN cp.state = 1 THEN 1 ELSE 0 END AS IsPinned,
                    CASE WHEN ca.status = 1 THEN 1 ELSE 0 END AS IsArchived
                FROM chat.identifier_chat AS ic_me
                JOIN chat.identifier_chat AS ic_other ON ic_me.id_msgchtgp = ic_other.id_msgchtgp AND ic_other.id_sph_user != @currentUserId
                JOIN contacts.contacts_register_nx AS nx ON nx.id_sph_user = ic_me.id_sph_user AND nx.id_user = ic_other.id_sph_user
                JOIN chat.type_chat AS tc ON ic_me.id_typcht = tc.id_typcht
                LEFT JOIN contacts.contacts_nickname cn ON ic_other.id_sph_user = cn.id_contact_user AND cn.id_sph_user = @currentUserId
                LEFT JOIN contacts.contacts_name_register cnr ON ic_other.id_sph_user = cnr.id_sph_user
                LEFT JOIN chat.chat_pinned cp ON ic_me.id_msgchtgp = cp.id_idtrcht AND cp.id_sph_user = @currentUserId
                LEFT JOIN chat.chat_archived ca ON ic_me.id_msgchtgp = ca.id_chtpn AND ca.id_sph_user = @currentUserId
                WHERE ic_me.id_sph_user = @currentUserId
                    AND (SELECT COUNT(1) FROM chat.identifier_chat WHERE id_msgchtgp = ic_me.id_msgchtgp) = 2
                    AND nx.state = 1

                UNION ALL

                -- 2. OBTENER GRUPOS
                SELECT
                    ic_me.id_msgchtgp,
                    0 AS contact_id,
                    gci.group_name AS display_name,
                    tc.name AS chat_type_name,
                    CASE WHEN cp.state = 1 THEN 1 ELSE 0 END AS IsPinned,
                    CASE WHEN ca.status = 1 THEN 1 ELSE 0 END AS IsArchived
                FROM chat.identifier_chat AS ic_me
                JOIN groups.group_chat_info AS gci ON ic_me.id_msgchtgp = gci.id_msgchtgp
                JOIN chat.type_chat AS tc ON ic_me.id_typcht = tc.id_typcht
                LEFT JOIN chat.chat_pinned cp ON ic_me.id_msgchtgp = cp.id_idtrcht AND cp.id_sph_user = @currentUserId
                LEFT JOIN chat.chat_archived ca ON ic_me.id_msgchtgp = ca.id_chtpn AND ca.id_sph_user = @currentUserId
                WHERE ic_me.id_sph_user = @currentUserId AND tc.id_typcht = 5; -- 5 = Grupo
                ";

                using (var cmdChats = new NpgsqlCommand(sqlChats, conn))
                {
                    cmdChats.Parameters.AddWithValue("currentUserId", idSphUserActual);
                    using (var reader = await cmdChats.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var chatGroupId = reader.GetInt64(0);
                            if (chats.ContainsKey(chatGroupId)) continue;
                            chats[chatGroupId] = new ChatPreviewModel
                            {
                                ChatId = chatGroupId,
                                ContactoId = reader.GetInt64(1),
                                Nombre = reader.GetString(2),
                                TipoChat = reader.GetString(3),
                                IsPinned = Convert.ToBoolean(reader["IsPinned"]),
                                IsArchived = Convert.ToBoolean(reader["IsArchived"]),
                                Mensajes = new ObservableCollection<MensajeModel>()
                            };
                        }
                    }
                }

                if (!chats.Any()) return new List<ChatPreviewModel>();

                var chatGroupIds = chats.Keys.ToList();

                const string sqlMensajes = @"
                SELECT 
                    mc.id_msgcht, mc.id_msgchtgp, mc.message, mc.date, mc.time, mc.id_sph_user, mc.id_typcnt,
                    cnr.name AS sender_name,
                    mci.file_path AS image_path,
                    mcf.file_path AS file_path
                FROM chat.message_chat AS mc
                LEFT JOIN contacts.contacts_name_register AS cnr ON mc.id_sph_user = cnr.id_sph_user
                LEFT JOIN chat.message_chat_image AS mci ON mc.id_msgcht = mci.id_msgcht
                LEFT JOIN chat.message_chat_file AS mcf ON mc.id_msgcht = mcf.id_msgcht
                WHERE mc.id_msgchtgp = ANY(@chatgroupids) 
                ORDER BY mc.date, mc.time ASC;";

                using (var cmdMensajes = new NpgsqlCommand(sqlMensajes, conn))
                {
                    cmdMensajes.Parameters.AddWithValue("chatgroupids", chatGroupIds);
                    using (var reader = await cmdMensajes.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            var chatGroupId = reader.GetInt64(reader.GetOrdinal("id_msgchtgp"));
                            if (chats.TryGetValue(chatGroupId, out var chat))
                            {
                                var contentTypeId = reader.GetInt64(reader.GetOrdinal("id_typcnt"));
                                var mensaje = new MensajeModel
                                {
                                    Content = reader.IsDBNull(reader.GetOrdinal("message")) ? null : reader.GetString(reader.GetOrdinal("message")),
                                    Hora = reader.GetDateTime(reader.GetOrdinal("date")).Date + reader.GetTimeSpan(reader.GetOrdinal("time")),

                                    // ----- CORRECCIÓN AQUÍ: Se quitó .Value -----
                                    EsPropio = reader.GetInt64(reader.GetOrdinal("id_sph_user")) == idSphUserActual,
                                    // -------------------------------------------

                                    ContentTypeId = contentTypeId,
                                    SenderName = reader.IsDBNull(reader.GetOrdinal("sender_name")) ? "Usuario" : reader.GetString(reader.GetOrdinal("sender_name")),
                                    ServerPath = contentTypeId switch
                                    {
                                        2 => reader.IsDBNull(reader.GetOrdinal("image_path")) ? null : reader.GetString(reader.GetOrdinal("image_path")),
                                        5 => reader.IsDBNull(reader.GetOrdinal("file_path")) ? null : reader.GetString(reader.GetOrdinal("file_path")),
                                        _ => null
                                    }
                                };
                                mensaje.ParentChatType = chat.TipoChat;
                                Debug.WriteLine($"[CARGA HISTORIAL] Chat: '{chat.Nombre}' | Remitente: '{mensaje.SenderName}' | Mensaje: '{mensaje.Content}'");
                                chat.Mensajes.Add(mensaje);
                            }
                        }
                    }
                }

                foreach (var chat in chats.Values)
                {
                    var ultimo = chat.Mensajes.LastOrDefault();
                    if (ultimo != null)
                    {
                        chat.UltimoMensaje = ultimo.Content;
                        chat.Hora = ultimo.Hora.ToShortTimeString();
                    }
                }
                return chats.Values.ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL CARGAR CHATS: {ex.Message}");
                return new List<ChatPreviewModel>();
            }
        }

        public async Task SetPinStatusAsync(long userId, long chatId, bool isPinned)
        {
            Debug.WriteLine($"--- INTENTANDO GUARDAR PIN --- UserId: {userId}, ChatId: {chatId}, IsPinned: {isPinned}");
            int newState = isPinned ? 1 : 0;

            const string sql = @"
            INSERT INTO chat.chat_pinned (id_sph_user, id_idtrcht, state)
            VALUES (@userId, @chatId, @state)
            ON CONFLICT (id_sph_user, id_idtrcht)
            DO UPDATE SET state = @state;";

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(sql, conn);

                cmd.Parameters.AddWithValue("userId", userId);
                cmd.Parameters.AddWithValue("chatId", chatId);
                cmd.Parameters.AddWithValue("state", newState);

                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL ACTUALIZAR ESTADO PIN: {ex.Message}");
            }
        }

        public async Task<List<FiltroModel>> ObtenerFiltrosDeChatAsync()
        {
            var filtros = new List<FiltroModel>();

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();

                var sql = "SELECT name FROM chat.type_chat ORDER BY id_typcht";

                using var cmd = new NpgsqlCommand(sql, conn);
                using var reader = await cmd.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    filtros.Add(new FiltroModel { Nombre = reader.GetString(0) });
                }

                var filtroTodos = filtros.FirstOrDefault(f => f.Nombre == "Todos");
                if (filtroTodos != null)
                {
                    filtroTodos.IsSelected = true;
                }
                else if (filtros.Any())
                {
                    filtros.First().IsSelected = true;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL CARGAR FILTROS DESDE LA BD: {ex.Message}");
                if (!filtros.Any())
                {
                    filtros.Add(new FiltroModel { Nombre = "Todos", IsSelected = true });
                }
            }

            return filtros;
        }

        public async Task GuardarMensajeDeArchivoAsync(ChatPreviewModel chat, MensajeModel mensaje, string rutaArchivo)
        {
            using var conn = ConexionBD.ObtenerConexionSphere();
            await conn.OpenAsync();
            using var transaction = await conn.BeginTransactionAsync();

            try
            {
                long chatGroupId = chat.ChatId;
                if (chatGroupId == 0)
                {
                    // ----- CORRECCIÓN AQUÍ -----
                    long currentUserId = UserSession.SphereUserId;
                    // -------------------------
                    long contactUserId = chat.ContactoId;
                    if (contactUserId == 0) throw new InvalidOperationException("No se puede crear un chat sin un ContactoId válido.");

                    int tipoChatId = 2;
                    using (var cmdType = new NpgsqlCommand("SELECT id_typcht FROM chat.type_chat WHERE name = @typeName", conn))
                    {
                        cmdType.Parameters.AddWithValue("typeName", chat.TipoChat);
                        var result = await cmdType.ExecuteScalarAsync();
                        if (result != null)
                        {
                            tipoChatId = Convert.ToInt32(result);
                        }
                    }

                    long? existingGroupId = await EncontrarChatDirectoAsync(currentUserId, contactUserId, conn);

                    chatGroupId = existingGroupId ?? await CrearChatDirectoAsync(currentUserId, contactUserId, tipoChatId, conn);
                    chat.ChatId = chatGroupId;
                }

                // ----- CORRECCIÓN AQUÍ -----
                long senderId = mensaje.EsPropio ? UserSession.SphereUserId : chat.ContactoId;
                // -------------------------

                const string messageSql = @"
                INSERT INTO chat.message_chat (id_msgchtgp, id_sph_user, message, id_typcnt, date, time, state)
                VALUES (@id_msgchtgp, @sent_by, @content, @id_typcnt, @date, @time, 1)
                RETURNING id_msgcht;";

                using var cmdMsg = new NpgsqlCommand(messageSql, conn) { Transaction = transaction };
                cmdMsg.Parameters.AddWithValue("id_msgchtgp", chatGroupId);
                cmdMsg.Parameters.AddWithValue("sent_by", senderId);
                cmdMsg.Parameters.AddWithValue("content", mensaje.FileName ?? "Archivo");
                cmdMsg.Parameters.AddWithValue("id_typcnt", mensaje.ContentTypeId);
                cmdMsg.Parameters.AddWithValue("date", mensaje.Hora.Date);
                cmdMsg.Parameters.AddWithValue("time", mensaje.Hora.TimeOfDay);
                var nuevoMensajeId = (long)await cmdMsg.ExecuteScalarAsync();

                string tablaContenido;
                switch (mensaje.ContentTypeId)
                {
                    case 2: tablaContenido = "chat.message_chat_image"; break;
                    case 5: tablaContenido = "chat.message_chat_file"; break;
                    default: throw new NotSupportedException("Tipo de contenido de archivo no soportado.");
                }

                var fileInfo = new FileInfo(rutaArchivo);
                string fileSql = $@"
                INSERT INTO {tablaContenido} (id_msgcht, file_path, file_name, file_size_bytes)
                VALUES (@id_msgcht, @file_path, @file_name, @file_size);";

                using var cmdFile = new NpgsqlCommand(fileSql, conn) { Transaction = transaction };
                cmdFile.Parameters.AddWithValue("id_msgcht", nuevoMensajeId);
                cmdFile.Parameters.AddWithValue("file_path", rutaArchivo);
                cmdFile.Parameters.AddWithValue("file_name", fileInfo.Name);
                cmdFile.Parameters.AddWithValue("file_size", fileInfo.Length);
                await cmdFile.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Debug.WriteLine($"[GuardarMensajeDeArchivoAsync] *** ERROR ***: {ex.Message}");
                throw;
            }
        }

        public async Task CrearChatConHistorialAsync(ChatPreviewModel chat)
        {
            if (chat.ChatId != 0) return;

            using var conn = ConexionBD.ObtenerConexionSphere();
            await conn.OpenAsync();
            using var transaction = await conn.BeginTransactionAsync();

            try
            {
                // ----- CORRECCIÓN AQUÍ -----
                long currentUserId = UserSession.SphereUserId;
                // -------------------------
                long contactUserId = chat.ContactoId;
                if (contactUserId == 0) throw new InvalidOperationException("No se puede guardar un chat sin un ContactoId válido.");

                int tipoChatId = 2;
                using (var cmdType = new NpgsqlCommand("SELECT id_typcht FROM chat.type_chat WHERE name = @typeName", conn) { Transaction = transaction })
                {
                    cmdType.Parameters.AddWithValue("typeName", chat.TipoChat);
                    var result = await cmdType.ExecuteScalarAsync();
                    if (result != null) tipoChatId = Convert.ToInt32(result);
                }

                long chatGroupId = await CrearChatDirectoAsync(currentUserId, contactUserId, tipoChatId, conn);
                chat.ChatId = chatGroupId;

                const string messageSql = @"
                INSERT INTO chat.message_chat (id_msgchtgp, id_sph_user, message, id_typcnt, date, time, state)
                VALUES (@id_msgchtgp, @sent_by, @content, @id_typcnt, @date, @time, 1);";

                foreach (var mensaje in chat.Mensajes)
                {
                    using var cmdMsg = new NpgsqlCommand(messageSql, conn) { Transaction = transaction };
                    long senderId = mensaje.EsPropio ? currentUserId : contactUserId;

                    cmdMsg.Parameters.AddWithValue("id_msgchtgp", chatGroupId);
                    cmdMsg.Parameters.AddWithValue("sent_by", senderId);
                    cmdMsg.Parameters.AddWithValue("content", mensaje.Content ?? (object)DBNull.Value);
                    cmdMsg.Parameters.AddWithValue("id_typcnt", mensaje.ContentTypeId);
                    cmdMsg.Parameters.AddWithValue("date", mensaje.Hora.Date);
                    cmdMsg.Parameters.AddWithValue("time", mensaje.Hora.TimeOfDay);
                    await cmdMsg.ExecuteNonQueryAsync();
                }

                await transaction.CommitAsync();
                Debug.WriteLine($"Chat con historial para ContactoId {contactUserId} guardado con éxito. Nuevo ChatId: {chatGroupId}");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Debug.WriteLine($"!!! ERROR AL GUARDAR CHAT CON HISTORIAL: {ex.Message}");
                throw;
            }
        }

        public async Task<ChatPreviewModel> CrearGrupoAsync(string nombre, string descripcion, string imagePath, List<long> participantIds)
        {
            long currentUserId = UserSession.SphereUserId;
            if (!participantIds.Contains(currentUserId))
            {
                participantIds.Add(currentUserId);
            }

            using var conn = ConexionBD.ObtenerConexionSphere();
            await conn.OpenAsync();
            using var transaction = await conn.BeginTransactionAsync();

            try
            {
                const string groupSql = @"
        INSERT INTO chat.message_chat_group (id_sph_user, register, state)
        VALUES (@creadorId, NOW(), 1) RETURNING id_msgchtgp;";

                using var cmdGroup = new NpgsqlCommand(groupSql, conn) { Transaction = transaction };
                cmdGroup.Parameters.AddWithValue("creadorId", currentUserId);
                var newChatGroupId = (long)await cmdGroup.ExecuteScalarAsync();

                const string groupInfoSql = @"
        INSERT INTO groups.group_chat_info (id_msgchtgp, group_name, group_description, group_image_path)
        VALUES (@id_msgchtgp, @group_name, @group_description, @group_image_path);";

                using var cmdGroupInfo = new NpgsqlCommand(groupInfoSql, conn) { Transaction = transaction };
                cmdGroupInfo.Parameters.AddWithValue("id_msgchtgp", newChatGroupId);
                cmdGroupInfo.Parameters.AddWithValue("group_name", nombre);
                cmdGroupInfo.Parameters.AddWithValue("group_description", string.IsNullOrWhiteSpace(descripcion) ? (object)DBNull.Value : descripcion);
                cmdGroupInfo.Parameters.AddWithValue("group_image_path", imagePath);
                await cmdGroupInfo.ExecuteNonQueryAsync();

                const string adminSql = @"
        INSERT INTO groups.group_admins (id_msgchtgp, id_sph_user)
        VALUES (@id_msgchtgp, @creadorId);";

                using var cmdAdmin = new NpgsqlCommand(adminSql, conn) { Transaction = transaction };
                cmdAdmin.Parameters.AddWithValue("id_msgchtgp", newChatGroupId);
                cmdAdmin.Parameters.AddWithValue("creadorId", currentUserId);
                await cmdAdmin.ExecuteNonQueryAsync();

                var identifierSql = new StringBuilder("INSERT INTO chat.identifier_chat (id_typcht, id_msgchtgp, id_sph_user, register, state) VALUES ");
                for (int i = 0; i < participantIds.Count; i++)
                {
                    identifierSql.Append($"(@tipo_chat_id, @id_msgchtgp, @userId{i}, NOW(), 1)");
                    if (i < participantIds.Count - 1)
                        identifierSql.Append(", ");
                }
                identifierSql.Append(';');

                using var cmdIdentifier = new NpgsqlCommand(identifierSql.ToString(), conn) { Transaction = transaction };
                cmdIdentifier.Parameters.AddWithValue("tipo_chat_id", 5); // 5 = Grupo
                cmdIdentifier.Parameters.AddWithValue("id_msgchtgp", newChatGroupId);
                for (int i = 0; i < participantIds.Count; i++)
                {
                    cmdIdentifier.Parameters.AddWithValue($"@userId{i}", participantIds[i]);
                }
                await cmdIdentifier.ExecuteNonQueryAsync();

                await transaction.CommitAsync();

                return new ChatPreviewModel
                {
                    ChatId = newChatGroupId,
                    Nombre = nombre,
                    UltimoMensaje = "Grupo creado",
                    Hora = DateTime.Now.ToShortTimeString(),
                    ImagenRuta = imagePath,
                    TipoChat = "Grupo",
                    Mensajes = new ObservableCollection<MensajeModel>()
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                Debug.WriteLine($"!!! ERROR AL CREAR GRUPO: {ex.Message}");
                return null;
            }
        }

        public async Task<GroupInfoModel?> ObtenerGrupoConIntegrantesAsync(long groupId)
        {
            var groupInfo = new GroupInfoModel();
            bool groupFound = false;
            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                const string sql = @"
                WITH LatestStatus AS (
                    SELECT DISTINCT ON (id_sph_user) id_sph_user, id_sttyp FROM profile.user_status_sphere WHERE state = 1 ORDER BY id_sph_user, register DESC
                )
                SELECT
                    gci.group_name, gci.group_description, gci.group_image_path,
                    ic.id_sph_user AS member_id, cnr.name AS member_name, cn.nickname,
                    
                    -- CAMBIO CLAVE: Se determina si es admin consultando la nueva tabla
                    (ga.id_sph_user IS NOT NULL) AS is_admin,
                    
                    uss.id_sttyp, st.name AS status_name, st.color_hex AS status_color_hex
                FROM groups.group_chat_info AS gci
                JOIN chat.identifier_chat AS ic ON gci.id_msgchtgp = ic.id_msgchtgp
                LEFT JOIN groups.group_admins AS ga ON ic.id_msgchtgp = ga.id_msgchtgp AND ic.id_sph_user = ga.id_sph_user
                LEFT JOIN contacts.contacts_name_register AS cnr ON ic.id_sph_user = cnr.id_sph_user
                LEFT JOIN contacts.contacts_nickname AS cn ON ic.id_sph_user = cn.id_contact_user AND cn.id_sph_user = @currentUserId
                LEFT JOIN LatestStatus AS uss ON ic.id_sph_user = uss.id_sph_user
                LEFT JOIN profile.user_status_types st ON uss.id_sttyp = st.id_sttyp
                WHERE gci.id_msgchtgp = @groupId;";

                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("groupId", groupId);
                cmd.Parameters.AddWithValue("currentUserId", UserSession.SphereUserId);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    if (!groupFound)
                    {
                        groupInfo.Nombre = reader.GetString(reader.GetOrdinal("group_name"));
                        groupInfo.Descripcion = reader.IsDBNull(reader.GetOrdinal("group_description")) ? string.Empty : reader.GetString(reader.GetOrdinal("group_description"));
                        groupInfo.ImagenRuta = reader.IsDBNull(reader.GetOrdinal("group_image_path")) ? "pack://application:,,,/Resources/Images/default_group_avatar.png" : reader.GetString(reader.GetOrdinal("group_image_path"));
                        groupFound = true;
                    }

                    UserStatus? userStatus = null;
                    if (!reader.IsDBNull(reader.GetOrdinal("status_name")))
                    {
                        userStatus = new UserStatus
                        {
                            IdSttyp = reader.GetInt64(reader.GetOrdinal("id_sttyp")),
                            Name = reader.GetString(reader.GetOrdinal("status_name")),
                            ColorHex = reader.IsDBNull(reader.GetOrdinal("status_color_hex")) ? "808080" : reader.GetString(reader.GetOrdinal("status_color_hex"))
                        };
                    }

                    var memberName = reader.IsDBNull(reader.GetOrdinal("member_name")) ? "Usuario Desconocido" : reader.GetString(reader.GetOrdinal("member_name"));
                    var memberNickname = reader.IsDBNull(reader.GetOrdinal("nickname")) ? null : reader.GetString(reader.GetOrdinal("nickname"));

                    var member = new GroupMemberModel
                    {
                        IdSphUser = reader.GetInt64(reader.GetOrdinal("member_id")),
                        NombreMostrado = !string.IsNullOrEmpty(memberNickname) ? memberNickname : memberName,
                        Nickname = memberNickname,
                        EsAdmin = reader.GetBoolean(reader.GetOrdinal("is_admin")),
                        Status = userStatus
                    };
                    groupInfo.Integrantes.Add(member);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"!!! ERROR AL OBTENER INFO DEL GRUPO: {ex.Message}");
                return null;
            }
            return groupFound ? groupInfo : null;
        }

        public async Task ActualizarEstadoAdminAsync(long groupId, long memberId, bool esAdmin)
        {
            string sql;
            if (esAdmin)
            {
                sql = @"INSERT INTO groups.group_admins (id_msgchtgp, id_sph_user)
                    VALUES (@groupId, @memberId)
                    ON CONFLICT (id_msgchtgp, id_sph_user) DO NOTHING;";
            }
            else
            {
                sql = @"DELETE FROM groups.group_admins
                    WHERE id_msgchtgp = @groupId AND id_sph_user = @memberId;";
            }

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("groupId", groupId);
                cmd.Parameters.AddWithValue("memberId", memberId);
                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"🔥 ERROR al actualizar estado de admin: {ex.Message}");
                throw;
            }
        }

        public async Task SetArchiveStatusAsync(long userId, long chatId, bool isArchived)
        {
            int newState = isArchived ? 1 : 0;

            const string sql = @"
            INSERT INTO chat.chat_archived (id_sph_user, id_chtpn, status, register)
            VALUES (@userId, @chatId, @status, NOW())
            ON CONFLICT (id_sph_user, id_chtpn) 
            DO UPDATE SET status = @status, register = NOW();";

            using var conn = ConexionBD.ObtenerConexionSphere();
            await conn.OpenAsync();

            await using var transaction = await conn.BeginTransactionAsync();

            try
            {
                using var cmd = new NpgsqlCommand(sql, conn) { Transaction = transaction };

                cmd.Parameters.AddWithValue("userId", userId);
                cmd.Parameters.AddWithValue("chatId", chatId);
                cmd.Parameters.AddWithValue("status", newState);

                int rowsAffected = await cmd.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
            }
        }

        public async Task ActualizarDescripcionGrupoAsync(long groupId, string nuevaDescripcion)
        {
            Debug.WriteLine("[DEBUG GUARDAR] 4. Entrando a ActualizarDescripcionGrupoAsync en el repositorio...");
            Debug.WriteLine($"[DEBUG GUARDAR]    -> Recibido Group ID: {groupId}");
            Debug.WriteLine($"[DEBUG GUARDAR]    -> Recibida Nueva Descripción: {nuevaDescripcion}");

            const string sql = @"
        UPDATE groups.group_chat_info
        SET group_description = @descripcion
        WHERE id_msgchtgp = @groupId;";

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(sql, conn);

                cmd.Parameters.AddWithValue("groupId", groupId);
                cmd.Parameters.AddWithValue("descripcion", nuevaDescripcion ?? (object)DBNull.Value);

                Debug.WriteLine("[DEBUG GUARDAR] 5. Ejecutando consulta UPDATE en la base de datos...");
                int rowsAffected = await cmd.ExecuteNonQueryAsync();
                Debug.WriteLine($"[DEBUG GUARDAR] 6. Consulta ejecutada. Filas afectadas: {rowsAffected}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DEBUG GUARDAR] 🔥 ERROR DE BASE DE DATOS: {ex.Message}");
                throw;
            }
        }

        public async Task AñadirIntegrantesAsync(long groupId, List<long> nuevosMemberIds)
        {
            if (!nuevosMemberIds.Any()) return;

            const int tipoChatId = 5;

            var queryBuilder = new StringBuilder("INSERT INTO chat.identifier_chat (id_typcht, id_msgchtgp, id_sph_user, register, state) VALUES ");

            for (int i = 0; i < nuevosMemberIds.Count; i++)
            {
                queryBuilder.Append($"(@tipoChatId, @groupId, @userId{i}, NOW(), 1)");
                if (i < nuevosMemberIds.Count - 1)
                {
                    queryBuilder.Append(", ");
                }
            }
            queryBuilder.Append(" ON CONFLICT (id_msgchtgp, id_sph_user) DO NOTHING;");

            try
            {
                using var conn = ConexionBD.ObtenerConexionSphere();
                await conn.OpenAsync();
                using var cmd = new NpgsqlCommand(queryBuilder.ToString(), conn);

                cmd.Parameters.AddWithValue("tipoChatId", tipoChatId);
                cmd.Parameters.AddWithValue("groupId", groupId);
                for (int i = 0; i < nuevosMemberIds.Count; i++)
                {
                    cmd.Parameters.AddWithValue($"@userId{i}", nuevosMemberIds[i]);
                }

                await cmd.ExecuteNonQueryAsync();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"🔥 ERROR al añadir integrantes: {ex.Message}");
                throw;
            }
        }
    }
}