using System.Security.Cryptography;

static class Access
{
    static string FileName=>Path.Combine(Program.Home,"Ustawienia","blokada.dat");
    internal static bool Locked=>File.Exists(FileName);
    internal static bool Check()
    {
        if(!Locked)return true;
        bool ok=false;
        var dialog=new Window { Title="Odblokuj ustawienia MF Launch Bar",Width=375,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterScreen,Topmost=true };
        var body=new StackPanel{Margin=new Thickness(20)};
        var box=new PasswordBox{Padding=new Thickness(6),Margin=new Thickness(0,8,0,12)};
        var prompt=new TextBlock{Text="Hasło ustawień"};
        var submit=Btn("Odblokuj",()=>{
            var data=File.ReadAllBytes(FileName);
            if(data.Length==48 && CryptographicOperations.FixedTimeEquals(data.AsSpan(16),Hash(box.Password,data[..16])))
            {ok=true;dialog.Close();}
            else prompt.Text="Nieprawidłowe hasło";
        });
        submit.IsDefault=true;
        body.Children.Add(prompt); body.Children.Add(box); body.Children.Add(submit);
        dialog.Content=body; dialog.Loaded+=(_,_)=>box.Focus();dialog.ShowDialog();
        return ok;
    }
    static byte[] Hash(string value,byte[] salt)=>Rfc2898DeriveBytes.Pbkdf2(value,salt,240000,HashAlgorithmName.SHA256,32);
    internal static void Set(string value)
    {
        if(value==""){File.Delete(FileName);return;}
        var salt=RandomNumberGenerator.GetBytes(16);
        File.WriteAllBytes(FileName,[..salt,..Hash(value,salt)]);
    }
}
public partial class Editor
{
    string? newPassword;
    void LockPage()
    {
        TitleRow("Ochrona ustawień");
        Hint("Lokalna blokada edycji. Nie zabezpiecza plików profilu przed osobą z dostępem do folderu programu.");
        var first=new PasswordBox();
        var again=new PasswordBox();
        Row("Nowe hasło",first); Row("Powtórz hasło",again);
        Actions(Btn("Ustaw hasło",()=>{
            if(first.Password.Length<6 || first.Password!=again.Password)throw new IOException("Podaj dwa razy to samo hasło (minimum 6 znaków).");
            newPassword=first.Password; first.Clear();again.Clear(); Status.Text="Zapisz zmiany, aby ustawić hasło";
        }),Btn("Wyłącz blokadę",()=>{newPassword="";Status.Text="Zapisz zmiany, aby wyłączyć blokadę";}));
    }
}
