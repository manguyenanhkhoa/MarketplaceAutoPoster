using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using Microsoft.Win32;
using MarketplaceAutoPoster.Models;
using MarketplaceAutoPoster.Services;
namespace MarketplaceAutoPoster;
public partial class MainWindow : Window
{
 private readonly DatabaseService _db=new(); private readonly BrowserService _browser=new();
 private readonly ObservableCollection<Listing> _items=[]; private Listing? _selected; private readonly List<string> _images=[];
 public MainWindow(){InitializeComponent();ListingsGrid.ItemsSource=_items;Reload();}
 private void Reload(){_items.Clear();foreach(var x in _db.GetAll())_items.Add(x);TotalText.Text=_items.Count.ToString();DraftText.Text=_items.Count(x=>x.Status=="Draft").ToString();ReviewText.Text=_items.Count(x=>x.Status=="Review").ToString();}
 private void New_Click(object sender,RoutedEventArgs e){_selected=null;TitleBox.Clear();PriceBox.Clear();LocationBox.Clear();DescriptionBox.Clear();CategoryBox.SelectedIndex=0;_images.Clear();UpdateImages();StatusText.Text="Đang tạo listing mới.";}
 private void ListingsGrid_SelectionChanged(object sender,System.Windows.Controls.SelectionChangedEventArgs e)
 {
  if(ListingsGrid.SelectedItem is not Listing x)return;_selected=x;TitleBox.Text=x.Title;PriceBox.Text=x.Price.ToString(CultureInfo.InvariantCulture);LocationBox.Text=x.Location;DescriptionBox.Text=x.Description;
  CategoryBox.SelectedIndex=Math.Max(0,CategoryBox.Items.Cast<System.Windows.Controls.ComboBoxItem>().ToList().FindIndex(i=>i.Content?.ToString()==x.Category));
  _images.Clear();_images.AddRange(x.Images);UpdateImages();
 }
 private void ChooseImages_Click(object sender,RoutedEventArgs e)
 {
  var d=new OpenFileDialog{Title="Chọn ảnh căn hộ",Filter="Image files|*.jpg;*.jpeg;*.png;*.webp",Multiselect=true};
  if(d.ShowDialog()==true){_images.Clear();_images.AddRange(d.FileNames);UpdateImages();}
 }
 private void UpdateImages()=>ImagesText.Text=_images.Count==0?"Chưa có ảnh":string.Join(Environment.NewLine,_images);
 private void Save_Click(object sender,RoutedEventArgs e)
 {
  if(string.IsNullOrWhiteSpace(TitleBox.Text)){MessageBox.Show("Vui lòng nhập tiêu đề.");return;}
  if(!decimal.TryParse(PriceBox.Text,NumberStyles.Number,CultureInfo.InvariantCulture,out var price)){MessageBox.Show("Giá phải là số, ví dụ 12000000.");return;}
  var x=_selected??new Listing();x.Title=TitleBox.Text.Trim();x.Price=price;x.Location=LocationBox.Text.Trim();x.Description=DescriptionBox.Text.Trim();
  x.Category=(CategoryBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString()??"Property Rentals";x.ImagePaths=string.Join('|',_images);x.Status="Draft";
  _db.Save(x);Reload();StatusText.Text="Đã lưu listing vào SQLite.";
 }
 private void ImportCsv_Click(object sender,RoutedEventArgs e)
 {
  var d=new OpenFileDialog{Filter="CSV files|*.csv"};if(d.ShowDialog()!=true)return;
  try{foreach(var x in CsvImportService.Read(d.FileName))_db.Save(x);Reload();StatusText.Text="Import CSV thành công.";}catch(Exception ex){MessageBox.Show(ex.Message,"Import lỗi");}
 }
 private void Delete_Click(object sender,RoutedEventArgs e)
 {
  if(_selected is null)return;if(MessageBox.Show($"Xóa listing '{_selected.Title}'?","Xác nhận",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  _db.Delete(_selected.Id);_selected=null;Reload();New_Click(sender,e);
 }
 private async void OpenMarketplace_Click(object sender,RoutedEventArgs e)
 {
  try{StatusText.Text="Đang mở Marketplace Mobile Web...";await _browser.OpenMarketplaceAsync();StatusText.Text="Marketplace đã mở. Đăng nhập thủ công nếu được yêu cầu.";}catch(Exception ex){MessageBox.Show(ex.Message,"Trình duyệt");}
 }
 private async void OpenFacebook_Click(object sender,RoutedEventArgs e)
 {
  try{await _browser.OpenFacebookAsync();StatusText.Text="Đã mở Facebook.";}catch(Exception ex){MessageBox.Show(ex.Message,"Trình duyệt");}
 }
 private async void Prepare_Click(object sender,RoutedEventArgs e)
 {
  if(_selected is null){MessageBox.Show("Hãy lưu và chọn một listing trước.");return;}
  try{await _browser.OpenMarketplaceAsync();_selected.Status="Review";_db.Save(_selected);Reload();StatusText.Text="Trang tạo bài đã mở. Hãy kiểm tra, nhập và tự xác nhận đăng.";}catch(Exception ex){MessageBox.Show(ex.Message,"Lỗi");}
 }
 protected override async void OnClosed(EventArgs e){await _browser.DisposeAsync();base.OnClosed(e);}
}