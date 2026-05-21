using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UPapp.Models
{
    public class Review
    {
        public int Id { get; set; }

        public int BookId { get; set; }
        public int UserId { get; set; }

        public string UserName { get; set; } = "";
        public string Text { get; set; } = "";

        public int Rating { get; set; }

        public bool IsFrozen { get; set; }
        public string? FrozenReason { get; set; }
    }
}
