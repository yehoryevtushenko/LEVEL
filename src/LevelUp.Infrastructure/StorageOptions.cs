namespace LevelUp.Infrastructure;
public sealed class StorageOptions
{
    public string Provider { get; set; } = "Json";
    public string SqlServerConnectionString { get; set; } = "Server=(localdb)\\MSSQLLocalDB;Database=LevelUpDB;Trusted_Connection=True;TrustServerCertificate=True";
}
