using System.IO;
using Microsoft.Data.Sqlite;
using MarketplaceAutoPoster.Models;

namespace MarketplaceAutoPoster.Services;
public sealed class DatabaseService
{
 private readonly string _connectionString;
 public DatabaseService()
 {
  var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MarketplaceAutoPoster");
  Directory.CreateDirectory(dir);
  _connectionString = new SqliteConnectionStringBuilder { DataSource = Path.Combine(dir, "marketplace.db") }.ToString();
  using var c = new SqliteConnection(_connectionString); c.Open();
  using var cmd = c.CreateCommand();
  cmd.CommandText = """
   CREATE TABLE IF NOT EXISTS Listings (
    Id INTEGER PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, Price REAL NOT NULL DEFAULT 0,
    Description TEXT NOT NULL DEFAULT '', Location TEXT NOT NULL DEFAULT '', Category TEXT NOT NULL DEFAULT '',
    ImagePaths TEXT NOT NULL DEFAULT '', Status TEXT NOT NULL DEFAULT 'Draft', UpdatedAt TEXT NOT NULL);
   """;
  cmd.ExecuteNonQuery();
 }
 public List<Listing> GetAll()
 {
  using var c = new SqliteConnection(_connectionString); c.Open();
  using var cmd = c.CreateCommand();
  cmd.CommandText = "SELECT Id,Title,Price,Description,Location,Category,ImagePaths,Status,UpdatedAt FROM Listings ORDER BY Id DESC";
  using var r = cmd.ExecuteReader(); var result = new List<Listing>();
  while (r.Read()) result.Add(new Listing { Id=r.GetInt32(0), Title=r.GetString(1), Price=r.GetDecimal(2), Description=r.GetString(3), Location=r.GetString(4), Category=r.GetString(5), ImagePaths=r.GetString(6), Status=r.GetString(7), UpdatedAt=DateTime.Parse(r.GetString(8)) });
  return result;
 }
 public void Save(Listing x)
 {
  using var c = new SqliteConnection(_connectionString); c.Open(); using var cmd = c.CreateCommand();
  cmd.CommandText = x.Id == 0
   ? "INSERT INTO Listings(Title,Price,Description,Location,Category,ImagePaths,Status,UpdatedAt) VALUES($t,$p,$d,$l,$c,$i,$s,$u)"
   : "UPDATE Listings SET Title=$t,Price=$p,Description=$d,Location=$l,Category=$c,ImagePaths=$i,Status=$s,UpdatedAt=$u WHERE Id=$id";
  cmd.Parameters.AddWithValue("$t",x.Title); cmd.Parameters.AddWithValue("$p",x.Price); cmd.Parameters.AddWithValue("$d",x.Description);
  cmd.Parameters.AddWithValue("$l",x.Location); cmd.Parameters.AddWithValue("$c",x.Category); cmd.Parameters.AddWithValue("$i",x.ImagePaths);
  cmd.Parameters.AddWithValue("$s",x.Status); cmd.Parameters.AddWithValue("$u",DateTime.Now.ToString("O"));
  if(x.Id!=0) cmd.Parameters.AddWithValue("$id",x.Id);
  cmd.ExecuteNonQuery();
 }
 public void Delete(int id)
 {
  using var c = new SqliteConnection(_connectionString); c.Open(); using var cmd=c.CreateCommand();
  cmd.CommandText="DELETE FROM Listings WHERE Id=$id"; cmd.Parameters.AddWithValue("$id",id); cmd.ExecuteNonQuery();
 }
}