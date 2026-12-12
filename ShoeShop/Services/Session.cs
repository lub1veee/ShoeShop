using ShoeShop.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ShoeShop.Services
{
    internal class Session
    {
        private const int ClientRoleId = 1;
        private const int ManagerRoleId = 2;
        private const int AdminRoleId = 3;

        public static User? CurrentUser = null;

        public static bool IsAdmin => CurrentUser?.RoleId == AdminRoleId;

        public static bool IsManager => CurrentUser?.RoleId == ManagerRoleId;

        public static bool IsClient => CurrentUser?.RoleId == ClientRoleId;

        public static bool IsStaff => IsAdmin || IsManager;

        public static string DisplayName => CurrentUser?.FullName ?? "Гость";

    }
}
