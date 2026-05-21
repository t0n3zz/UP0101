using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UPapp.Models
{
    public class Complaint
    {
        public int Id { get; set; }

        public string TargetType { get; set; } = "";
        public int TargetId { get; set; }

        public string Reason { get; set; } = "";
        public string Status { get; set; } = "Ожидает рассмотрения";
    }
}
