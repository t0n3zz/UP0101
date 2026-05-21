using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Microsoft.Data.SqlClient;
using UPapp.Data;
using UPapp.Models;

namespace UPapp.Services
{
    public static class DataStorageService
    {
        // Если не работает — попробуй .\SQLEXPRESS или (localdb)\MSSQLLocalDB
        public static string ConnectionString { get; set; } =
            "Server=localhost;Database=ChitaiPishiNeSpishi;Integrated Security=true;TrustServerCertificate=true;";

        private static SqlConnection Open()
        {
            var conn = new SqlConnection(ConnectionString);
            conn.Open();
            return conn;
        }

        // Перебирает стандартные варианты имени сервера, возвращает true если нашёл
        public static bool TryAutoDetectConnection()
        {
            string[] candidates =
            {
                "Server=localhost;Database=ChitaiPishiNeSpishi;Integrated Security=true;TrustServerCertificate=true;",
                "Server=.\\SQLEXPRESS;Database=ChitaiPishiNeSpishi;Integrated Security=true;TrustServerCertificate=true;",
                "Server=(localdb)\\MSSQLLocalDB;Database=ChitaiPishiNeSpishi;Integrated Security=true;TrustServerCertificate=true;",
                "Server=.;Database=ChitaiPishiNeSpishi;Integrated Security=true;TrustServerCertificate=true;"
            };
            foreach (var cs in candidates)
            {
                try { using var c = new SqlConnection(cs); c.Open(); ConnectionString = cs; return true; }
                catch { }
            }
            return false;
        }

        // ── Маппинг ролей ────────────────────────────────────────────────────
        private static readonly Dictionary<int, UserRole> _roleById = new();
        private static readonly Dictionary<UserRole, int> _idByRole = new();

        private static void LoadRoleMaps(SqlConnection conn)
        {
            _roleById.Clear(); _idByRole.Clear();
            using var cmd = new SqlCommand("SELECT RoleId, RoleName FROM Roles", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                int id = r.GetInt32(0);
                UserRole role = r.GetString(1) switch
                {
                    "Администратор" => UserRole.Admin,
                    "Автор" => UserRole.Author,
                    _ => UserRole.User
                };
                _roleById[id] = role;
                _idByRole[role] = id;
            }
        }

        // ── Инициализация схемы ──────────────────────────────────────────────
        // Добавляет недостающие столбцы и тестовые роли, которых нет в оригинальном скрипте
        private static void EnsureSchema(SqlConnection conn)
        {
            string sql = @"
                -- Роли
                IF NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName='Пользователь')
                    INSERT INTO Roles(RoleName) VALUES('Пользователь');
                IF NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName='Автор')
                    INSERT INTO Roles(RoleName) VALUES('Автор');
                IF NOT EXISTS (SELECT 1 FROM Roles WHERE RoleName='Администратор')
                    INSERT INTO Roles(RoleName) VALUES('Администратор');

                -- FrozenReason для книг (не было в исходной схеме)
                IF NOT EXISTS (
                    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME='Books' AND COLUMN_NAME='FrozenReason')
                    ALTER TABLE Books ADD FrozenReason nvarchar(500) NULL;

                -- FrozenReason для пользователей
                IF NOT EXISTS (
                    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME='Users' AND COLUMN_NAME='FrozenReason')
                    ALTER TABLE Users ADD FrozenReason nvarchar(500) NULL;

                -- Status для жалоб (не было в исходной схеме)
                IF NOT EXISTS (
                    SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME='Complaints' AND COLUMN_NAME='Status')
                    ALTER TABLE Complaints
                        ADD Status nvarchar(50) NOT NULL
                            CONSTRAINT DF_Complaints_Status DEFAULT 'Ожидает рассмотрения';";

            using var cmd = new SqlCommand(sql, conn);
            cmd.ExecuteNonQuery();
        }

        // ── LOAD ─────────────────────────────────────────────────────────────
        public static void Load()
        {
            try
            {
                using var conn = Open();
                EnsureSchema(conn);
                LoadRoleMaps(conn);
                LoadUsers(conn);
                LoadBooks(conn);
                LoadReviews(conn);
                RecalcRatings();
                LoadReadingLists(conn);
                LoadComplaints(conn);
                LoadRequests(conn);

                // Если БД пустая — засеиваем тестовыми данными
                if (TestData.Users.Count == 0)
                    SeedAndSave(conn);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка подключения к БД:\n{ex.Message}\n\n" +
                    "Проверьте строку подключения в DataStorageService.ConnectionString.",
                    "Ошибка БД");
            }
        }

        private static void LoadUsers(SqlConnection conn)
        {
            var list = new List<User>();
            using var cmd = new SqlCommand(
                "SELECT UserId,Login,PasswordHash,Email,DisplayName,RoleId,IsFrozen,FrozenReason FROM Users",
                conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new User
                {
                    Id = r.GetInt32(0),
                    Login = r.GetString(1),
                    Password = r.GetString(2),
                    Email = r.GetString(3),
                    Name = r.GetString(4),
                    Role = _roleById.TryGetValue(r.GetInt32(5), out var role) ? role : UserRole.User,
                    IsFrozen = r.GetBoolean(6),
                    FrozenReason = r.IsDBNull(7) ? null : r.GetString(7)
                });
            }
            TestData.Users = list;
        }

        private static void LoadBooks(SqlConnection conn)
        {
            var genres = new Dictionary<int, List<string>>();
            using (var gCmd = new SqlCommand(
                "SELECT bg.BookId, g.GenreName FROM BookGenres bg JOIN Genres g ON bg.GenreId=g.GenreId",
                conn))
            using (var gr = gCmd.ExecuteReader())
            {
                while (gr.Read())
                {
                    int bid = gr.GetInt32(0);
                    if (!genres.ContainsKey(bid)) genres[bid] = new List<string>();
                    genres[bid].Add(gr.GetString(1));
                }
            }

            var list = new List<Book>();
            using var cmd = new SqlCommand(@"
                SELECT b.BookId,b.Title,b.Description,b.CoverPath,b.ContentText,
                       b.AuthorId,u.DisplayName,b.IsFrozen,b.FrozenReason
                FROM Books b
                JOIN Users u ON b.AuthorId=u.UserId", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                int bid = r.GetInt32(0);
                list.Add(new Book
                {
                    Id = bid,
                    Title = r.GetString(1),
                    Description = r.IsDBNull(2) ? "" : r.GetString(2),
                    CoverPath = r.IsDBNull(3) ? "" : r.GetString(3),
                    Text = r.IsDBNull(4) ? "" : r.GetString(4),
                    AuthorId = r.GetInt32(5),
                    AuthorName = r.GetString(6),
                    Genres = genres.TryGetValue(bid, out var g) ? g : new List<string>(),
                    IsFrozen = r.GetBoolean(7),
                    FrozenReason = r.IsDBNull(8) ? null : r.GetString(8),
                    Rating = 0
                });
            }
            TestData.Books = list;
        }

        private static void LoadReviews(SqlConnection conn)
        {
            var list = new List<Review>();
            using var cmd = new SqlCommand(@"
                SELECT r.ReviewId,r.BookId,r.UserId,u.DisplayName,r.ReviewText,r.Rating
                FROM Reviews r
                JOIN Users u ON r.UserId=u.UserId", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Review
                {
                    Id = r.GetInt32(0),
                    BookId = r.GetInt32(1),
                    UserId = r.GetInt32(2),
                    UserName = r.GetString(3),
                    Text = r.IsDBNull(4) ? "" : r.GetString(4),
                    Rating = r.GetInt32(5)
                });
            }
            TestData.Reviews = list;
        }

        private static void RecalcRatings()
        {
            foreach (var book in TestData.Books)
            {
                var br = TestData.Reviews.Where(rv => rv.BookId == book.Id && !rv.IsFrozen).ToList();
                book.Rating = br.Count > 0 ? Math.Round(br.Average(rv => rv.Rating), 1) : 0;
            }
        }

        private static void LoadReadingLists(SqlConnection conn)
        {
            var list = new List<BookListItem>();
            using var cmd = new SqlCommand(
                "SELECT ReadingListId,UserId,BookId,Section FROM ReadingLists", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new BookListItem
                {
                    Id = r.GetInt32(0),
                    UserId = r.GetInt32(1),
                    BookId = r.GetInt32(2),
                    ListType = SectionToType(r.GetString(3))
                });
            }
            TestData.BookListItems = list;
        }

        private static void LoadComplaints(SqlConnection conn)
        {
            var list = new List<Complaint>();
            using var cmd = new SqlCommand(
                "SELECT ComplaintId,BookId,ReviewId,Reason,Status FROM Complaints", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                bool hasBook = !r.IsDBNull(1);
                bool hasReview = !r.IsDBNull(2);
                list.Add(new Complaint
                {
                    Id = r.GetInt32(0),
                    TargetType = hasBook ? "Книга" : "Отзыв",
                    TargetId = hasBook ? r.GetInt32(1) : (hasReview ? r.GetInt32(2) : 0),
                    Reason = r.IsDBNull(3) ? "" : r.GetString(3),
                    Status = r.IsDBNull(4) ? "Ожидает рассмотрения" : r.GetString(4)
                });
            }
            TestData.Complaints = list;
        }

        private static void LoadRequests(SqlConnection conn)
        {
            var list = new List<UserRequest>();

            using (var cmd = new SqlCommand(@"
                SELECT rr.RequestId,rr.UserId,u.DisplayName,rr.RequestStatus
                FROM RoleRequests rr
                JOIN Users u ON rr.UserId=u.UserId", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new UserRequest
                    {
                        Id = r.GetInt32(0),
                        UserId = r.GetInt32(1),
                        UserName = r.GetString(2),
                        Type = "Получение роли автора",
                        Text = "Пользователь хочет получить роль автора.",
                        Status = DbToAppStatus(r.GetString(3))
                    });
                }
            }

            using (var cmd = new SqlCommand(@"
                SELECT ur.UnfreezeId,ur.UserId,u.DisplayName,ur.BookId,ur.Reason,ur.RequestStatus
                FROM UnfreezeRequests ur
                JOIN Users u ON ur.UserId=u.UserId", conn))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    bool isBook = !r.IsDBNull(3);
                    string bookTitle = "";
                    if (isBook)
                        bookTitle = TestData.Books.FirstOrDefault(b => b.Id == r.GetInt32(3))?.Title ?? "";

                    list.Add(new UserRequest
                    {
                        Id = 10000 + r.GetInt32(0),
                        UserId = r.GetInt32(1),
                        UserName = r.GetString(2),
                        Type = isBook ? "Снятие заморозки книги" : "Снятие заморозки аккаунта",
                        Text = isBook
                                     ? $"Автор просит снять заморозку с книги: {bookTitle}"
                                     : (r.IsDBNull(4) ? "" : r.GetString(4)),
                        Status = DbToAppStatus(r.GetString(5))
                    });
                }
            }

            TestData.UserRequests = list;
        }

        // ── Начальные данные (если БД пустая) ────────────────────────────────
        private static void SeedAndSave(SqlConnection conn)
        {
            TestData.Users = new List<User>
            {
                new() { Id=0, Name="Обычный пользователь", Login="user",   Email="user@mail.ru",   Password="123", Role=UserRole.User },
                new() { Id=0, Name="Автор Кроликов",        Login="author", Email="author@mail.ru", Password="123", Role=UserRole.Author },
                new() { Id=0, Name="Администратор",         Login="admin",  Email="admin@mail.ru",  Password="123", Role=UserRole.Admin },
                new() { Id=0, Name="Замороженный пользователь", Login="frozen", Email="frozen@mail.ru", Password="123",
                        Role=UserRole.User, IsFrozen=true, FrozenReason="Нарушение правил сообщества" }
            };
            SaveUsers(conn);  // заполнит реальные Id из IDENTITY

            int authorId = TestData.Users.FirstOrDefault(u => u.Login == "author")?.Id ?? 2;

            TestData.Books = new List<Book>
            {
                new() { Id=0, Title="Маленькая книга маленького автора",
                        Description="История о начинающем писателе, который решил опубликовать свою первую книгу.",
                        Text="Глава 1. Однажды маленький автор сел за стол и задумался...",
                        AuthorId=authorId, AuthorName="Автор Кроликов",
                        Genres=new(){"Приключения","Комедия"}, Rating=0 },
                new() { Id=0, Title="Кролик, который не списывал",
                        Description="Добрая детская история о честности, учёбе и ценности собственных знаний.",
                        Text="Глава 1. Кролик посмотрел на домашнее задание и тяжело вздохнул...",
                        AuthorId=authorId, AuthorName="Автор Кроликов",
                        Genres=new(){"Сказка","Учёба"}, Rating=0 },
                new() { Id=0, Title="Читай и пиши",
                        Description="Книга о том, как важно читать, писать и взращивать собственные мысли и идеи.",
                        Text="Глава 1. Всё началось с библиотеки...",
                        AuthorId=authorId, AuthorName="Автор Кроликов",
                        Genres=new(){"Драма","Повседневность"}, Rating=0 }
            };
            SaveBooks(conn);

            int userId = TestData.Users.FirstOrDefault(u => u.Login == "user")?.Id ?? 1;
            int book1Id = TestData.Books.FirstOrDefault(b => b.Title.StartsWith("Маленькая"))?.Id ?? 1;
            int book2Id = TestData.Books.FirstOrDefault(b => b.Title.StartsWith("Кролик"))?.Id ?? 2;

            TestData.Reviews = new List<Review>
            {
                new() { Id=0, BookId=book1Id, UserId=userId, UserName="Обычный пользователь", Text="Очень милая книга ^^", Rating=5 },
                new() { Id=0, BookId=book2Id, UserId=userId, UserName="Обычный пользователь", Text="Приемлемо", Rating=4 }
            };
            SaveReviews(conn);
            RecalcRatings();

            TestData.Complaints = new List<Complaint>();
            TestData.BookListItems = new List<BookListItem>();
            TestData.UserRequests = new List<UserRequest>();
        }

        // ── SAVE ─────────────────────────────────────────────────────────────
        public static void Save()
        {
            try
            {
                using var conn = Open();
                SaveUsers(conn);
                SaveBooks(conn);
                SaveReviews(conn);
                SaveReadingLists(conn);
                SaveComplaints(conn);
                SaveRequests(conn);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения в БД:\n{ex.Message}", "Ошибка БД");
            }
        }

        private static void SaveUsers(SqlConnection conn)
        {
            foreach (var u in TestData.Users)
            {
                if (!_idByRole.TryGetValue(u.Role, out int roleId)) roleId = 1;

                if (u.Id > 0)
                {
                    using var upd = new SqlCommand(@"
                        UPDATE Users
                        SET Login=@l,PasswordHash=@p,Email=@e,DisplayName=@n,
                            RoleId=@r,IsFrozen=@f,FrozenReason=@fr
                        WHERE UserId=@id", conn);
                    upd.Parameters.AddWithValue("@id", u.Id);
                    upd.Parameters.AddWithValue("@l", u.Login);
                    upd.Parameters.AddWithValue("@p", u.Password);
                    upd.Parameters.AddWithValue("@e", u.Email);
                    upd.Parameters.AddWithValue("@n", u.Name);
                    upd.Parameters.AddWithValue("@r", roleId);
                    upd.Parameters.AddWithValue("@f", u.IsFrozen);
                    upd.Parameters.AddWithValue("@fr", (object?)u.FrozenReason ?? DBNull.Value);
                    if (upd.ExecuteNonQuery() > 0) continue;
                }

                using var ins = new SqlCommand(@"
                    INSERT INTO Users(Login,PasswordHash,Email,DisplayName,RoleId,IsFrozen,FrozenReason)
                    VALUES(@l,@p,@e,@n,@r,@f,@fr);
                    SELECT SCOPE_IDENTITY();", conn);
                ins.Parameters.AddWithValue("@l", u.Login);
                ins.Parameters.AddWithValue("@p", u.Password);
                ins.Parameters.AddWithValue("@e", u.Email);
                ins.Parameters.AddWithValue("@n", u.Name);
                ins.Parameters.AddWithValue("@r", roleId);
                ins.Parameters.AddWithValue("@f", u.IsFrozen);
                ins.Parameters.AddWithValue("@fr", (object?)u.FrozenReason ?? DBNull.Value);
                u.Id = Convert.ToInt32(ins.ExecuteScalar());
            }
        }

        private static void SaveBooks(SqlConnection conn)
        {
            foreach (var b in TestData.Books)
            {
                bool updated = false;

                if (b.Id > 0)
                {
                    using var upd = new SqlCommand(@"
                        UPDATE Books
                        SET Title=@t,Description=@d,ContentText=@tx,CoverPath=@c,
                            AuthorId=@a,IsFrozen=@f,FrozenReason=@fr
                        WHERE BookId=@id", conn);
                    upd.Parameters.AddWithValue("@id", b.Id);
                    upd.Parameters.AddWithValue("@t", b.Title);
                    upd.Parameters.AddWithValue("@d", (object?)b.Description ?? DBNull.Value);
                    upd.Parameters.AddWithValue("@tx", (object?)b.Text ?? DBNull.Value);
                    upd.Parameters.AddWithValue("@c", (object?)b.CoverPath ?? DBNull.Value);
                    upd.Parameters.AddWithValue("@a", b.AuthorId);
                    upd.Parameters.AddWithValue("@f", b.IsFrozen);
                    upd.Parameters.AddWithValue("@fr", (object?)b.FrozenReason ?? DBNull.Value);
                    updated = upd.ExecuteNonQuery() > 0;
                }

                if (!updated)
                {
                    using var ins = new SqlCommand(@"
                        INSERT INTO Books(Title,Description,ContentText,CoverPath,AuthorId,IsFrozen,FrozenReason)
                        VALUES(@t,@d,@tx,@c,@a,@f,@fr);
                        SELECT SCOPE_IDENTITY();", conn);
                    ins.Parameters.AddWithValue("@t", b.Title);
                    ins.Parameters.AddWithValue("@d", (object?)b.Description ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@tx", (object?)b.Text ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@c", (object?)b.CoverPath ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@a", b.AuthorId);
                    ins.Parameters.AddWithValue("@f", b.IsFrozen);
                    ins.Parameters.AddWithValue("@fr", (object?)b.FrozenReason ?? DBNull.Value);
                    b.Id = Convert.ToInt32(ins.ExecuteScalar());
                }

                // Жанры: удаляем и вставляем заново
                using (var del = new SqlCommand("DELETE FROM BookGenres WHERE BookId=@id", conn))
                {
                    del.Parameters.AddWithValue("@id", b.Id);
                    del.ExecuteNonQuery();
                }

                foreach (var genreName in b.Genres)
                {
                    using var gCmd = new SqlCommand(@"
                        IF NOT EXISTS(SELECT 1 FROM Genres WHERE GenreName=@g)
                            INSERT INTO Genres(GenreName) VALUES(@g);
                        SELECT GenreId FROM Genres WHERE GenreName=@g;", conn);
                    gCmd.Parameters.AddWithValue("@g", genreName);
                    int gid = Convert.ToInt32(gCmd.ExecuteScalar());

                    using var link = new SqlCommand(@"
                        IF NOT EXISTS(SELECT 1 FROM BookGenres WHERE BookId=@b AND GenreId=@g)
                            INSERT INTO BookGenres(BookId,GenreId) VALUES(@b,@g);", conn);
                    link.Parameters.AddWithValue("@b", b.Id);
                    link.Parameters.AddWithValue("@g", gid);
                    link.ExecuteNonQuery();
                }
            }
        }

        private static void SaveReviews(SqlConnection conn)
        {
            foreach (var rv in TestData.Reviews)
            {
                if (rv.Id > 0)
                {
                    using var upd = new SqlCommand(
                        "UPDATE Reviews SET ReviewText=@t,Rating=@r WHERE ReviewId=@id", conn);
                    upd.Parameters.AddWithValue("@id", rv.Id);
                    upd.Parameters.AddWithValue("@t", (object?)rv.Text ?? DBNull.Value);
                    upd.Parameters.AddWithValue("@r", rv.Rating);
                    if (upd.ExecuteNonQuery() > 0) continue;
                }

                try
                {
                    using var ins = new SqlCommand(@"
                        INSERT INTO Reviews(BookId,UserId,ReviewText,Rating)
                        VALUES(@b,@u,@t,@r);
                        SELECT SCOPE_IDENTITY();", conn);
                    ins.Parameters.AddWithValue("@b", rv.BookId);
                    ins.Parameters.AddWithValue("@u", rv.UserId);
                    ins.Parameters.AddWithValue("@t", (object?)rv.Text ?? DBNull.Value);
                    ins.Parameters.AddWithValue("@r", rv.Rating);
                    rv.Id = Convert.ToInt32(ins.ExecuteScalar());
                }
                catch { /* UNIQUE (UserId, BookId) — дублирующий отзыв */ }
            }
        }

        private static void SaveReadingLists(SqlConnection conn)
        {
            foreach (var item in TestData.BookListItems)
            {
                string section = TypeToSection(item.ListType);

                using var upd = new SqlCommand(
                    "UPDATE ReadingLists SET Section=@s WHERE UserId=@u AND BookId=@b", conn);
                upd.Parameters.AddWithValue("@s", section);
                upd.Parameters.AddWithValue("@u", item.UserId);
                upd.Parameters.AddWithValue("@b", item.BookId);
                if (upd.ExecuteNonQuery() > 0) continue;

                try
                {
                    using var ins = new SqlCommand(@"
                        INSERT INTO ReadingLists(UserId,BookId,Section) VALUES(@u,@b,@s);
                        SELECT SCOPE_IDENTITY();", conn);
                    ins.Parameters.AddWithValue("@u", item.UserId);
                    ins.Parameters.AddWithValue("@b", item.BookId);
                    ins.Parameters.AddWithValue("@s", section);
                    item.Id = Convert.ToInt32(ins.ExecuteScalar());
                }
                catch { }
            }
        }

        private static void SaveComplaints(SqlConnection conn)
        {
            foreach (var c in TestData.Complaints)
            {
                if (c.TargetType == "Автор") continue;

                object bookId = c.TargetType == "Книга" ? c.TargetId : DBNull.Value;
                object reviewId = c.TargetType == "Отзыв" ? c.TargetId : DBNull.Value;
                int userId = AppState.CurrentUser?.Id ?? 1;

                if (c.Id > 0)
                {
                    using var upd = new SqlCommand(
                        "UPDATE Complaints SET Status=@s WHERE ComplaintId=@id", conn);
                    upd.Parameters.AddWithValue("@id", c.Id);
                    upd.Parameters.AddWithValue("@s", c.Status);
                    if (upd.ExecuteNonQuery() > 0) continue;
                }

                using var ins = new SqlCommand(@"
                    INSERT INTO Complaints(UserId,BookId,ReviewId,Reason,Status)
                    VALUES(@u,@b,@rv,@r,@s);
                    SELECT SCOPE_IDENTITY();", conn);
                ins.Parameters.AddWithValue("@u", userId);
                ins.Parameters.AddWithValue("@b", bookId);
                ins.Parameters.AddWithValue("@rv", reviewId);
                ins.Parameters.AddWithValue("@r", c.Reason);
                ins.Parameters.AddWithValue("@s", c.Status);
                c.Id = Convert.ToInt32(ins.ExecuteScalar());
            }
        }

        private static void SaveRequests(SqlConnection conn)
        {
            foreach (var req in TestData.UserRequests)
            {
                string dbStatus = AppToDbStatus(req.Status);

                if (req.Type == "Получение роли автора")
                {
                    int realId = req.Id < 10000 ? req.Id : 0;
                    if (realId > 0)
                    {
                        using var upd = new SqlCommand(
                            "UPDATE RoleRequests SET RequestStatus=@s WHERE RequestId=@id", conn);
                        upd.Parameters.AddWithValue("@id", realId);
                        upd.Parameters.AddWithValue("@s", dbStatus);
                        if (upd.ExecuteNonQuery() > 0) continue;
                    }
                    using var ins = new SqlCommand(@"
                        INSERT INTO RoleRequests(UserId,RequestStatus) VALUES(@u,@s);
                        SELECT SCOPE_IDENTITY();", conn);
                    ins.Parameters.AddWithValue("@u", req.UserId);
                    ins.Parameters.AddWithValue("@s", dbStatus);
                    req.Id = Convert.ToInt32(ins.ExecuteScalar());
                }
                else if (req.Type is "Снятие заморозки аккаунта" or "Снятие заморозки книги")
                {
                    int realId = req.Id >= 10000 ? req.Id - 10000 : 0;
                    if (realId > 0)
                    {
                        using var upd = new SqlCommand(
                            "UPDATE UnfreezeRequests SET RequestStatus=@s WHERE UnfreezeId=@id", conn);
                        upd.Parameters.AddWithValue("@id", realId);
                        upd.Parameters.AddWithValue("@s", dbStatus);
                        if (upd.ExecuteNonQuery() > 0) continue;
                    }
                    object bookId = DBNull.Value;
                    if (req.Type == "Снятие заморозки книги")
                    {
                        var book = TestData.Books.FirstOrDefault(b => req.Text.Contains(b.Title));
                        if (book != null) bookId = book.Id;
                    }
                    using var ins = new SqlCommand(@"
                        INSERT INTO UnfreezeRequests(UserId,BookId,Reason,RequestStatus)
                        VALUES(@u,@b,@r,@s);
                        SELECT SCOPE_IDENTITY();", conn);
                    ins.Parameters.AddWithValue("@u", req.UserId);
                    ins.Parameters.AddWithValue("@b", bookId);
                    ins.Parameters.AddWithValue("@r", req.Text);
                    ins.Parameters.AddWithValue("@s", dbStatus);
                    int newId = Convert.ToInt32(ins.ExecuteScalar());
                    req.Id = 10000 + newId;
                }
            }
        }

        // ── Конверторы ───────────────────────────────────────────────────────
        private static BookListType SectionToType(string s) => s switch
        {
            "Прочитано" => BookListType.Completed,
            "Читаю" => BookListType.Reading,
            "Заброшено" => BookListType.Abandoned,
            _ => BookListType.Planned
        };

        private static string TypeToSection(BookListType t) => t switch
        {
            BookListType.Completed => "Прочитано",
            BookListType.Reading => "Читаю",
            BookListType.Abandoned => "Заброшено",
            _ => "В планах"
        };

        private static string DbToAppStatus(string s) => s switch
        {
            "Одобрено" => "Принята",
            "Отклонено" => "Отклонена",
            _ => "Ожидает рассмотрения"
        };

        private static string AppToDbStatus(string s) => s switch
        {
            "Принята" => "Одобрено",
            "Отклонена" => "Отклонено",
            _ => "На рассмотрении"
        };

        public static User? Login(string login, string password)
        {
            try
            {
                using var conn = Open();

                // Убеждаемся, что маппинг ролей загружен
                LoadRoleMaps(conn);

                using var cmd = new SqlCommand(@"
            SELECT UserId, Login, PasswordHash, Email, DisplayName, RoleId, IsFrozen, FrozenReason
            FROM Users 
            WHERE Login = @login AND PasswordHash = @password", conn);
                cmd.Parameters.AddWithValue("@login", login);
                cmd.Parameters.AddWithValue("@password", password);

                using var r = cmd.ExecuteReader();
                if (r.Read())
                {
                    int roleId = r.GetInt32(5);

                    // Маппинг ролей по ID
                    UserRole role;
                    if (roleId == 3)
                        role = UserRole.Admin;
                    else if (roleId == 2)
                        role = UserRole.Author;
                    else
                        role = UserRole.User;

                    return new User
                    {
                        Id = r.GetInt32(0),
                        Login = r.GetString(1),
                        Password = r.GetString(2),
                        Email = r.GetString(3),
                        Name = r.GetString(4),
                        Role = role,
                        IsFrozen = r.GetBoolean(6),
                        FrozenReason = r.IsDBNull(7) ? null : r.GetString(7)
                    };
                }
                return null;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Login error: {ex.Message}");
                return null;
            }
        }

        public static bool LoginExists(string login)
        {
            try
            {
                using var conn = Open();
                using var cmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Login = @login", conn);
                cmd.Parameters.AddWithValue("@login", login);
                return (int)cmd.ExecuteScalar() > 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool EmailExists(string email)
        {
            try
            {
                using var conn = Open();
                using var cmd = new SqlCommand("SELECT COUNT(1) FROM Users WHERE Email = @email", conn);
                cmd.Parameters.AddWithValue("@email", email);
                return (int)cmd.ExecuteScalar() > 0;
            }
            catch
            {
                return false;
            }
        }

        public static void RegisterUser(User user)
        {
            try
            {
                using var conn = Open();

                // Получаем RoleId для обычного пользователя
                int roleId = 1;
                using var roleCmd = new SqlCommand("SELECT RoleId FROM Roles WHERE RoleName = 'Пользователь'", conn);
                var result = roleCmd.ExecuteScalar();
                if (result != null)
                    roleId = Convert.ToInt32(result);

                using var cmd = new SqlCommand(@"
            INSERT INTO Users (Login, PasswordHash, Email, DisplayName, RoleId, IsFrozen, FrozenReason)
            VALUES (@login, @password, @email, @name, @roleId, 0, NULL);
            SELECT SCOPE_IDENTITY();", conn);
                cmd.Parameters.AddWithValue("@login", user.Login);
                cmd.Parameters.AddWithValue("@password", user.Password);
                cmd.Parameters.AddWithValue("@email", user.Email);
                cmd.Parameters.AddWithValue("@name", user.Name);
                cmd.Parameters.AddWithValue("@roleId", roleId);

                user.Id = Convert.ToInt32(cmd.ExecuteScalar());

                // Обновляем TestData
                TestData.Users.Add(user);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка регистрации: {ex.Message}");
            }
        }
    }
}
