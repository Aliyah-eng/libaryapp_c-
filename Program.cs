 using System;
using Microsoft.Data.Sqlite;
using System.Collections.Generic;
    abstract class Book
    {
        
        public int Id {get; set;}
    public string Title { get; set; }
    public string Author { get; set; }

    public int Copies { get; set; }
    public Book(string title, string author, int copies)
    {
    Title = title ?? "Untitled";
    Author = author ?? "Unknown";
    Copies = copies;
    }
    public abstract void Display();
    }
    class PrintedBook : Book
    {
    public int Pages { get; set; }
    public PrintedBook(string title, string author, int copies, int pages)
    : base(title, author, copies)
    {
    Pages = pages;
    }
    public override void Display()
    {
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine($"[Printed] {Title} by {Author} - {Copies} copies ({Pages} pages)");
    Console.ResetColor();
    }
    }
    class EBook  : Book
    {
    public double FileSizeMB { get; set; }
    public EBook(string title, string author, int copies, double size)
    : base(title, author, copies)
    {
    FileSizeMB = size;
    }
    public override void Display()
    {
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"[EBook] {Title} by {Author} - {Copies} copies ({FileSizeMB} MB)");
    Console.ResetColor();
    }
    }
    // === MEMBERS ===
    abstract class Member
    {
    public int Id { get; set; }
    public string Name { get; set; }
    protected Member(string name)
    {
    Name = name ?? "Unknown";
    }
    public abstract double CalculateLateFee(int daysLate);
    public virtual void Display()
    {
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"Member: {Name}");
    Console.ResetColor();
    }
    }
    class RegularMember : Member
    {
    public RegularMember(string name) : base(name) { }
    public override double CalculateLateFee(int daysLate) => daysLate * 0.5;
    }
    class PremiumMember : Member
    {
    public PremiumMember(string name) : base(name) { }
    public override double CalculateLateFee(int daysLate) => daysLate * 0.2;
    }
// === DATABASE HELPER ===
class Database
{

    private const string connectionString = "Data Source=libary.db";


    public static void Initialize()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        string createBooks = @"CREATE TABLE IF NOT EXISTS Books(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Copies INT,
    Type TEXT,
    Title TEXT,
     Author Text,
    Extra REAL
    )";
        using (var cmd = connection.CreateCommand()) { cmd.CommandText = createBooks; cmd.ExecuteNonQuery(); }
        string createMembers = @"CREATE TABLE IF NOT EXISTS Members(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Name TEXT,
     Title TEXT,
     Author Text,
    Type TEXT
    )";
        using (var cmd = connection.CreateCommand()) { cmd.CommandText = createMembers; cmd.ExecuteNonQuery(); }
        string createBorrow = @"CREATE TABLE IF NOT EXISTS BorrowRecords(
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    MemberName TEXT,
    DueDate TEXT,
    BookTitle Text,
    Returned INT DEFAULT 0 
    )";
        using (var cmd = connection.CreateCommand()) { cmd.CommandText = createBorrow; cmd.ExecuteNonQuery(); }
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Database initialized successfully!");
        Console.ResetColor();
    }
    public static void AddBook(Book book)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        string insert = "INSERT INTO Books (Title, Author, Copies, Type, Extra) VALUES (@t,@a,@c,@type,@extra)";
        using var cmd = connection.CreateCommand();
        cmd.CommandText = insert;
        cmd.Parameters.AddWithValue("@t", book.Title);
        cmd.Parameters.AddWithValue("@a", book.Author);
        cmd.Parameters.AddWithValue("@c", book.Copies);
        cmd.Parameters.AddWithValue("@type", book is EBook ? "EBook" : "Printed");
        cmd.Parameters.AddWithValue("@extra", book is EBook eb ? eb.FileSizeMB : ((PrintedBook)book).Pages);
        cmd.ExecuteNonQuery();
    }
    public static void UpdateCopies(string title, int newCopies)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string update = "UPDATE Books SET Copies=@c WHERE Title=@t";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = update;
        cmd.Parameters.AddWithValue("@c", newCopies);
        cmd.Parameters.AddWithValue("@t", title ?? "");
        cmd.ExecuteNonQuery();
    }
    public static int GetCopies(string title)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string query = "SELECT Copies FROM Books WHERE Title=@t";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = query;
        cmd.Parameters.AddWithValue("@t", title ?? "");
        var result = cmd.ExecuteScalar();
        return result == null ? 0 : Convert.ToInt32(result);
    }
    public static void AddBorrowRecord(string member, string book, DateTime borrowDate, DateTime dueDate)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string insert = "INSERT INTO BorrowRecords (MemberName, BookTitle, BorrowDate, DueDate) VALUES (@m,@b,@bd,@dd)";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = insert;
        cmd.Parameters.AddWithValue("@m", member ?? "");
        cmd.Parameters.AddWithValue("@b", book ?? "");
        cmd.Parameters.AddWithValue("@bd", borrowDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("@dd", dueDate.ToString("yyyy-MM-dd"));
        cmd.ExecuteNonQuery();
    }
    public static void MarkReturned(string member, string book)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string update = "UPDATE BorrowRecords SET Returned=1 WHERE MemberName=@m AND BookTitle=@b AND Returned=0";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = update;
        cmd.Parameters.AddWithValue("@m", member ?? "");
        cmd.Parameters.AddWithValue("@b", book ?? "");
        cmd.ExecuteNonQuery();
    }
    public static (DateTime, DateTime)? GetBorrowDates(string member, string book)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string query = "SELECT BorrowDate, DueDate FROM BorrowRecords WHERE MemberName=@m AND BookTitle=@b AND Returned=0";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = query;
        cmd.Parameters.AddWithValue("@m", member ?? "");
        cmd.Parameters.AddWithValue("@b", book ?? "");
        using var reader = cmd.ExecuteReader();
        if (reader.Read())
        {
            var borrow = DateTime.Parse(reader.GetString(0));
            var due = DateTime.Parse(reader.GetString(1));
            return (borrow, due);
        }
        return null;
    }
    public static List<Book> LoadBooks()
    {
        var books = new List<Book>();
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string query = "SELECT Title, Author, Copies, Type, Extra FROM Books";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = query;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string title = reader.GetString(0);
            string author = reader.GetString(1);
            int copies = reader.GetInt32(2);
            string type = reader.GetString(3);
            double extra = reader.GetDouble(4);
            Book book = type == "EBook" ? new EBook(title, author, copies, extra) : new PrintedBook(title, author, copies, (int)extra);
            books.Add(book);
        }
        return books;
    }
    public static List<Member> LoadMembers()
    {
        var members = new List<Member>();
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        string query = "SELECT Name, Type FROM Members";
        using var cmd = conn.CreateCommand();
        cmd.CommandText = query;
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            string name = reader.GetString(0);
            string type = reader.GetString(1);
            Member member = type == "Regular" ? new RegularMember(name) : new PremiumMember(name);
            members.Add(member);
        }
        return members;
    }
    public static void AddMember(Member member)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        string insert = "INSERT INTO Members (Name, Type) VALUES (@n,@t)";
        using var cmd = connection.CreateCommand();
        cmd.CommandText = insert;
        cmd.Parameters.AddWithValue("@n", member.Name);
        cmd.Parameters.AddWithValue("@t", member is RegularMember ? "Regular" : "Premium");
        cmd.ExecuteNonQuery();
    }

}

    class Program
    {
        
   

    static List<Book> books = new();
    static List<Member> members = new();
    static void Main()
    {
        Console.Title = "Library Management System";
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("=== LIBRARY MANAGEMENT SYSTEM ===");
        Console.ResetColor();
        Database.Initialize();
        books = Database.LoadBooks();
        members = Database.LoadMembers();
        while (true)
        {
            Console.WriteLine("\n1. Add Book\n2. Display Books\n3. Add Member\n4. Display Members\n5. Borrow Book\n6. Return Book\n7. Calculate Late Fee\n8. Search Book\n9. Search Member\n0. Exit");
            Console.Write("Choose an option: ");
            string choice = Console.ReadLine() ?? "";
            switch (choice)
            {
                case "1": AddBook();
                    break;
                case "2": DisplayBooks();
                    break;
                case "3": AddMember();
                    break;
                case "4": DisplayMembers();
                    break;
                case "5": BorrowBook();
                    break;
                case "6": ReturnBook();
                    break;
                case "7": CalculateLateFee();
                    break;
                case "8": SearchBook();
                    break;
                case "9": SearchMember();
                    break;
                case "0": return;
                default: Console.WriteLine("Invalid choice.");
                    break;
            }
        }
    }
     
    static void AddBook()
    {
    Console.Write("Title: ");
    string title = Console.ReadLine() ?? "Untitled";
    Console.Write("Author: ");
    string author = Console.ReadLine() ?? "Unknown";
    Console.Write("Copies: ");
    int copies = int.TryParse(Console.ReadLine(), out int c) ? c : 0;
    Console.Write("Type (1=EBook, 2=Printed): ");
    string type = Console.ReadLine() ?? "2";
    Book book = type == "1"
    ? new EBook(title, author, copies, 5.6)
    : new PrintedBook(title, author, copies, 250);
    books.Add(book);
    Database.AddBook(book);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine("Book added successfully!");
    Console.ResetColor();
    }
    static void DisplayBooks()
    {
    if (books.Count == 0) { Console.WriteLine("No books available."); return; }
    Console.WriteLine("\n=== BOOK LIST ===");
    foreach (var b in books) b.Display();
    }
    static void DisplayMembers()
    {
    if (members.Count == 0) { Console.WriteLine("No members found."); return; }
    Console.WriteLine("\n=== MEMBER LIST ===");
    foreach (var m in members) m.Display();
    }
    static void AddMember()
    {
    Console.Write("Name: ");
    string name = Console.ReadLine() ?? "Unknown";
    Console.Write("Type (1=Regular, 2=Premium): ");
    string type = Console.ReadLine() ?? "1";
    Member m = type == "1" ? new RegularMember(name) : new PremiumMember(name);
    members.Add(m);
    Database.AddMember(m);
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("Member added successfully!");
    Console.ResetColor();
    }
    static void BorrowBook()
    {
    Console.Write("Member name: ");
    string member = Console.ReadLine() ?? "";
    Console.Write("Book title: ");
    string bookTitle = Console.ReadLine() ?? "";
    int available = Database.GetCopies(bookTitle);
    if (available <= 0)
    {
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("No copies available!");
    Console.ResetColor();
    return;
    }
    DateTime borrowDate = DateTime.Now;
    DateTime dueDate = borrowDate.AddDays(7);
    Database.AddBorrowRecord(member, bookTitle, borrowDate, dueDate);
    Database.UpdateCopies(bookTitle, available - 1);
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"{member} borrowed '{bookTitle}'. Due date: {dueDate:yyyy-MM-dd}");
    Console.ResetColor();
    }
    static void ReturnBook()
    {
    Console.Write("Member name: ");
    string? member = Console.ReadLine() ?? "";
    Console.Write("Book title: ");
    string? bookTitle = Console.ReadLine() ??"";
    var dates = Database.GetBorrowDates(member, bookTitle);
    if (dates == null) { Console.WriteLine("No active borrow record found."); return; }
    var (borrowDate, dueDate) = dates.Value;
        DateTime returnDate = DateTime.Now;
    int daysLate = (returnDate - dueDate).Days;
    if (daysLate < 0) daysLate = 0;
    var mem = members.Find(m => m.Name == member);
    double fine = mem != null ? mem.CalculateLateFee(daysLate) : daysLate * 0.5;
    Database.MarkReturned(member, bookTitle);
    int available = Database.GetCopies(bookTitle);
    Database.UpdateCopies(bookTitle, available + 1);
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"{member} returned '{bookTitle}'. Fine: ${fine:F2}");
    Console.ResetColor();
    }
    static void CalculateLateFee()
    {
    Console.Write("Enter member name: ");
    string name = Console.ReadLine() ??"";
    var member = members.Find(m => m.Name == name);
    if (member == null) { Console.WriteLine("Member not found."); return; }
    Console.Write("Days late: ");
    int days = int.TryParse(Console.ReadLine(), out int d) ? d : 0;
    double fee = member.CalculateLateFee(days);
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"Late fee for {member.Name}: ${fee:F2}");
    Console.ResetColor();
    }
    static void SearchBook()
    {
    Console.Write("Enter book title to search: ");
    string query = Console.ReadLine() ?? "";
    var results = books.FindAll(b => b.Title.Contains(query, StringComparison.OrdinalIgnoreCase));
    if (results.Count == 0) Console.WriteLine("No books found.");
    else
    {
    Console.WriteLine("\n=== SEARCH RESULTS ===");
    foreach (var b in results) b.Display();
    }
    }
    static void SearchMember()
    {
    Console.Write("Enter member name to search: ");
    string query = Console.ReadLine() ?? "";
    var results = members.FindAll(m => m.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
    if (results.Count == 0) Console.WriteLine("No members found.");
    else
    {
    Console.WriteLine("\n=== SEARCH RESULTS ===");
    foreach (var m in results) m.Display();
    }
    }
    }