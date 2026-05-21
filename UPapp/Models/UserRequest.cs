using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UPapp.Models
{
    public class UserRequest
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public string UserName { get; set; } = "";

        public string Type { get; set; } = "";
        public string Text { get; set; } = "";

        public string Status { get; set; } = "Ожидает рассмотрения";
    }
}
