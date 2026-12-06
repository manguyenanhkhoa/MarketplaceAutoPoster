using System.IO;
using MarketplaceAutoPoster.Models;

namespace MarketplaceAutoPoster.Services;
public static class CsvImportService
{
 // CSV columns: Title,Price,Description,Location,Category,ImagePaths
 public static List<Listing> Read(string path)
 {
  var lines=File.ReadAllLines(path); var output=new List<Listing>();
  foreach(var line in lines.Skip(1))
  {
   if(string.IsNullOrWhiteSpace(line)) continue;
   var c=Parse(line); if(c.Count<3) continue;
   decimal.TryParse(c.ElementAtOrDefault(1),System.Globalization.NumberStyles.Number,System.Globalization.CultureInfo.InvariantCulture,out var price);
   output.Add(new Listing{Title=c.ElementAtOrDefault(0)??"",Price=price,Description=c.ElementAtOrDefault(2)??"",Location=c.ElementAtOrDefault(3)??"",Category=c.ElementAtOrDefault(4)??"Property Rentals",ImagePaths=c.ElementAtOrDefault(5)??""});
  }
  return output;
 }
 private static List<string> Parse(string line)
 {
  var result=new List<string>(); var b=new System.Text.StringBuilder(); bool q=false;
  for(int i=0;i<line.Length;i++){char ch=line[i]; if(ch=='"'){if(q&&i+1<line.Length&&line[i+1]=='"'){b.Append('"');i++;}else q=!q;}else if(ch==','&&!q){result.Add(b.ToString());b.Clear();}else b.Append(ch);}
  result.Add(b.ToString()); return result;
 }
}