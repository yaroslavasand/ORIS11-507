namespace MyHttpServer.ORM.UnitTests;

[TestClass]
public sealed class OrmContextTests
{
    [TestMethod]
    public void Constructor_NullConnectionString_Throws()
    {
        Assert.ThrowsException<ArgumentNullException>(
            () => new OrmContext(null!));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Constructor_EmptyConnectionString_Throws(
        string connectionString)
    {
        Assert.ThrowsException<ArgumentException>(
            () => new OrmContext(connectionString));
    }

    [TestMethod]
    public void Constructor_ValidConnectionString_Creates()
    {
        var context = new OrmContext(
            "Server=localhost;Database=OrisDb;" +
            "Integrated Security=True;" +
            "TrustServerCertificate=True;");

        Assert.IsNotNull(context);
    }
}
