using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UPapp.Models
{
    public class BookListItem
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public int BookId { get; set; }

        public BookListType ListType { get; set; }
    }
}
