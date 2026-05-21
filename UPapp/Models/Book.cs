using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UPapp.Models
{
    public class Book
    {
        public int Id { get; set; }

        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Text { get; set; } = "";

        public string CoverPath { get; set; } = "";

        public int AuthorId { get; set; }
        public string AuthorName { get; set; } = "";

        public List<string> Genres { get; set; } = new();

        public double Rating { get; set; }

        public bool IsFrozen { get; set; }
        public string? FrozenReason { get; set; }
    }
}
