namespace Sphere.Core.Entities
{
    public static class UserSession
    {
        private static long? _apiUserId;
        private static long? _sphereUserId;
        private static string? _userName;

        public static long ApiUserId
        {
            get
            {
                if (!_apiUserId.HasValue)
                    throw new InvalidOperationException("No hay sesión activa (ApiUserId).");
                return _apiUserId.Value;
            }
        }

        public static long SphereUserId
        {
            get
            {
                if (!_sphereUserId.HasValue)
                    throw new InvalidOperationException("No hay sesión activa (SphereUserId).");
                return _sphereUserId.Value;
            }
        }

        public static string UserName
        {
            get
            {
                if (string.IsNullOrEmpty(_userName))
                    throw new InvalidOperationException("Nombre de usuario no disponible en la sesión.");
                return _userName;
            }
        }

        public static bool IsLoggedIn => _apiUserId.HasValue && _sphereUserId.HasValue;

        public static void StartSession(long apiUserId, long sphereUserId, string userName)
        {
            _apiUserId = apiUserId;
            _sphereUserId = sphereUserId;
            _userName = userName;
        }

        public static void EndSession()
        {
            _apiUserId = null;
            _sphereUserId = null;
            _userName = null;
        }
    }
}
