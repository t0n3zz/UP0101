using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UPapp.Models;

namespace UPapp.Services
{
    public class AppState
    {
        public static User? CurrentUser { get; set; }

        public static bool IsLoggedIn => CurrentUser != null;

        public static bool IsAdmin => CurrentUser?.Role == UserRole.Admin;

        public static bool IsAuthor => CurrentUser?.Role == UserRole.Author;

        public static void Logout()
        {
            CurrentUser = null;
        }
    }
}
