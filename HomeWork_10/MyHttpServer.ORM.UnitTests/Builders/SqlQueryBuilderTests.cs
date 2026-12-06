using MyHttpServer.ORM.Builders;

namespace MyHttpServer.ORM.UnitTests.Builders;

[TestClass]
public sealed class SqlQueryBuilderTests
{
    private sealed class User
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public int Age { get; set; }
    }

    private sealed class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public decimal Price { get; set; }
    }

    private sealed class OnlyIdModel
    {
        public int Id { get; set; }
    }

    [TestMethod]
    [DataRow("Users", "[Users]")]
    [DataRow("Products", "[Products]")]
    [DataRow("_temp1", "[_temp1]")]
    public void EscapeIdentifier_ValidName_ReturnsBracketed(
        string name,
        string expected)
    {
        Assert.AreEqual(
            expected,
            SqlQueryBuilder.EscapeIdentifier(name));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("1Users")]
    [DataRow("my table")]
    [DataRow("Users;DROP")]
    [DataRow("Users--")]
    public void EscapeIdentifier_InvalidName_Throws(string name)
    {
        Assert.ThrowsException<ArgumentException>(
            () => SqlQueryBuilder.EscapeIdentifier(name));
    }

    [TestMethod]
    public void BuildSelectAll_ReturnsSelectFromTable()
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildSelectAll("Users");

        Assert.AreEqual("SELECT * FROM [Users]", query.Query);
        Assert.AreEqual(0, query.Parameters.Count);
    }

    [TestMethod]
    public void BuildSelectById_UsesIdParameter()
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildSelectById("Users", 7);

        Assert.AreEqual(
            "SELECT * FROM [Users] WHERE [Id] = @Id",
            query.Query);
        Assert.AreEqual(7, query.Parameters["@Id"]);
    }

    [TestMethod]
    public void BuildInsert_ExcludesIdAndUsesParameters()
    {
        var user = new User
        {
            Id = 10,
            Name = "Oleg",
            Email = "oleg@example.com",
            Age = 22
        };

        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildInsert("Users", user);

        Assert.AreEqual(
            "INSERT INTO [Users] ([Name], [Email], [Age]) " +
            "VALUES (@Name, @Email, @Age)",
            query.Query);

        Assert.IsFalse(query.Parameters.ContainsKey("@Id"));
        Assert.AreEqual("Oleg", query.Parameters["@Name"]);
        Assert.AreEqual(
            "oleg@example.com",
            query.Parameters["@Email"]);
        Assert.AreEqual(22, query.Parameters["@Age"]);
    }

    [TestMethod]
    public void BuildUpdate_DoesNotChangePrimaryKey()
    {
        var user = new User
        {
            Id = 99,
            Name = "Oleg",
            Email = "newoleg@example.com",
            Age = 23
        };

        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildUpdate("Users", 1, user);

        Assert.AreEqual(
            "UPDATE [Users] " +
            "SET [Name] = @Name, [Email] = @Email, " +
            "[Age] = @Age WHERE [Id] = @Id",
            query.Query);

        StringAssert.Contains(query.Query, "WHERE [Id] = @Id");
        Assert.IsFalse(query.Query.Contains("SET [Id]"));
        Assert.AreEqual(1, query.Parameters["@Id"]);
        Assert.AreEqual(
            "newoleg@example.com",
            query.Parameters["@Email"]);
    }

    [TestMethod]
    public void BuildDelete_UsesIdParameter()
    {
        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildDelete("Users", 1);

        Assert.AreEqual(
            "DELETE FROM [Users] WHERE [Id] = @Id",
            query.Query);
        Assert.AreEqual(1, query.Parameters["@Id"]);
    }

    [TestMethod]
    public void BuildInsert_WorksForDifferentModelTypes()
    {
        var product = new Product
        {
            Name = "Хлеб",
            Price = 39.90m
        };

        SqlQueryBuilder.SqlQuery query =
            SqlQueryBuilder.BuildInsert("Products", product);

        Assert.AreEqual(
            "INSERT INTO [Products] ([Name], [Price]) " +
            "VALUES (@Name, @Price)",
            query.Query);
        Assert.AreEqual("Хлеб", query.Parameters["@Name"]);
        Assert.AreEqual(39.90m, query.Parameters["@Price"]);
    }

    [TestMethod]
    public void BuildInsert_ModelWithoutWritableProperties_Throws()
    {
        var model = new OnlyIdModel { Id = 1 };

        Assert.ThrowsException<InvalidOperationException>(
            () => SqlQueryBuilder.BuildInsert("Users", model));
    }

    [TestMethod]
    public void BuildUpdate_ModelWithoutWritableProperties_Throws()
    {
        var model = new OnlyIdModel { Id = 1 };

        Assert.ThrowsException<InvalidOperationException>(
            () => SqlQueryBuilder.BuildUpdate(
                "Users",
                1,
                model));
    }

    [TestMethod]
    public void BuildInsert_NullEntity_Throws()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => SqlQueryBuilder.BuildInsert<User>(
                "Users",
                null!));
    }

    [TestMethod]
    public void BuildSelectAll_InvalidTableName_Throws()
    {
        Assert.ThrowsException<ArgumentException>(
            () => SqlQueryBuilder.BuildSelectAll(
                "Users; DROP TABLE Users"));
    }
}
