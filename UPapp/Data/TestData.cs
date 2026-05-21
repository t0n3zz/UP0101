using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UPapp.Models;

namespace UPapp.Data
{
    public static class TestData
    {
        public static List<User> Users { get; set; } = new()
        {
            new User
            {
                Id = 1,
                Name = "Обычный пользователь",
                Login = "user",
                Email = "user@mail.ru",
                Password = "123",
                Role = UserRole.User
            },

            new User
            {
                Id = 2,
                Name = "Автор Кроликов",
                Login = "author",
                Email = "author@mail.ru",
                Password = "123",
                Role = UserRole.Author
            },

            new User
            {
                Id = 3,
                Name = "Администратор",
                Login = "admin",
                Email = "admin@mail.ru",
                Password = "123",
                Role = UserRole.Admin
            },

            new User
            {
                Id = 4,
                Name = "Замороженный пользователь",
                Login = "frozen",
                Email = "frozen@mail.ru",
                Password = "123",
                Role = UserRole.User,
                IsFrozen = true,
                FrozenReason = "Нарушение правил сообщества"
            }
        };

        public static List<Book> Books { get; set; } = new()
        {
            new Book
            {
                Id = 1,
                Title = "Маленькая книга маленького автора",
                Description = "История о начинающем писателе, который решил опубликовать свою первую книгу.",
                Text = "Глава 1. Однажды маленький автор сел за стол и задумался...",
                CoverPath = "",
                AuthorId = 2,
                AuthorName = "Автор Невельный",
                Genres = new List<string> { "Приключения", "Комедия" },
                Rating = 4.7
            },

            new Book
            {
                Id = 2,
                Title = "Кролик, который не списывал",
                Description = "Добрая детская история о честности, учёбе и ценности собственных знаний.",
                Text = "Глава 1. Кролик посмотрел на домашнее задание и тяжело вздохнул...",
                CoverPath = "",
                AuthorId = 2,
                AuthorName = "Автор Невельный",
                Genres = new List<string> { "Сказка", "Учёба" },
                Rating = 4.3
            },

            new Book
            {
                Id = 3,
                Title = "Читай и пиши",
                Description = "Книга о том, как важно читать, писать и взращивать собственные мысли и идеи.",
                Text = "Глава 1. Всё началось с библиотеки...",
                CoverPath = "",
                AuthorId = 2,
                AuthorName = "Автор Невельный",
                Genres = new List<string> { "Драма", "Повседневность" },
                Rating = 4.9
            }
        };

        public static List<Review> Reviews { get; set; } = new()
        {
            new Review
            {
                Id = 1,
                BookId = 1,
                UserId = 1,
                UserName = "Обычный пользователь",
                Text = "Очень милая книга ^^",
                Rating = 5
            },

            new Review
            {
                Id = 2,
                BookId = 2,
                UserId = 1,
                UserName = "Обычный пользователь",
                Text = "Приемлемо",
                Rating = 4
            }
        };

        public static List<Complaint> Complaints { get; set; } = new();

        public static List<BookListItem> BookListItems { get; set; } = new();

        public static List<UserRequest> UserRequests { get; set; } = new();
    }
}
