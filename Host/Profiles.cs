using Microsoft.Win32;

public partial class Editor
{
    void LoadDraft(Profile profile)
    {
        profile.AutoBackup=draft.AutoBackup;
        draft=profile;
        index=0;
        group=-1;
        Sync();
        RefreshPage();
        Status.Text=UiText.Get("Podgląd profilu · kliknij Zastosuj lub OK");
    }

    void Profiles()
    {
        TitleRow(UiText.Get("Profile wszystkich pasków"));
        Hint(UiText.Get("Sprawdź podgląd i zatwierdź zmiany przyciskiem „Zastosuj” lub „OK”."));
        Actions(Btn(UiText.Get("Zapisz profil…"),()=>{
            var path=SaveAs("Profile",UiText.Get("Profil JSON|*.json"),"Paski.json");
            if(path==null) return;
            if(path.Equals(Program.FileName,StringComparison.OrdinalIgnoreCase))
                throw new IOException(UiText.Get("Wybierz inną nazwę niż plik bieżących ustawień."));
            draft.Save(path);
            Status.Text=UiText.Get("Zapisano profil");
        }),Btn(UiText.Get("Wczytaj profil…"),()=>{
            var dialog=new OpenFileDialog { InitialDirectory=Path.Combine(Program.Home,"Profile"),
                Filter=UiText.Get("Profile paska|*.json;*.zip|Profil JSON|*.json|Pełna konfiguracja ZIP|*.zip") };
            if(dialog.ShowDialog(this)!=true) return;
            if(Path.GetExtension(dialog.FileName).Equals(".zip",StringComparison.OrdinalIgnoreCase))
            {
                if(Confirm(UiText.Get("Wczytuj tylko zaufane profile. Rozpakować skróty i grafiki do nowego folderu w katalogu „Profile”? Pliki pozostaną tam również po anulowaniu zmian.")))
                    LoadDraft(ProfileZip.Read(dialog.FileName));
            }
            else LoadDraft(Profile.Read(dialog.FileName));
        }),Btn(UiText.Get("Przywróć ustawienia domyślne"),()=>{
            if(Confirm(UiText.Get("Zastąpić podgląd wszystkich pasków jednym domyślnym paskiem? Zmiana zacznie obowiązywać dopiero po zapisaniu.")))
                LoadDraft(new Profile());
        }));
        TitleRow(UiText.Get("Kopie zapasowe"));
        Toggle(UiText.Get("Automatycznie twórz kopię przed zmianą ustawień"),draft.AutoBackup,v=>draft.AutoBackup=v);
        Hint(UiText.Get("Kopie mają datę i godzinę. Możesz je usunąć ręcznie."));
        Actions(Btn(UiText.Get("Zarządzaj kopiami zapasowymi…"),ManageBackups));
        TitleRow(UiText.Get("Przenoszenie na inny komputer"));
        Hint(UiText.Get("ZIP zawiera profil, skórki, ikony, skróty i podmenu. Programy zainstaluj osobno."));
        Actions(Btn(UiText.Get("Eksportuj kompletną konfigurację do ZIP…"),()=>{
            var path=SaveAs("Profile",UiText.Get("Konfiguracja ZIP|*.zip"),"MF Launch Bar-"+DateTime.Now.ToString("yyyy-MM-dd")+".zip");
            if(path==null) return;
            var result=ProfileZip.Save(draft,path);
            Status.Text=UiText.Format("Zapisano ZIP · skróty: {result.count}", "Zapisano ZIP · skróty: {0}", result.count);
            if(result.missing>0) MessageBox.Show(this,UiText.Format("Nie znaleziono części skrótów ({result.missing}). Listę zapisano w ZIP w pliku „Brakujące skróty.txt”.", "Nie znaleziono części skrótów ({0}). Listę zapisano w ZIP w pliku „Brakujące skróty.txt”.", result.missing),UiText.Get("Eksport konfiguracji"));
        }));
    }

    void ManageBackups()
    {
        var dialog=new Window { Owner=this,Title=UiText.Get("Kopie zapasowe wszystkich pasków"),Width=660,Height=440,
            MinHeight=320,MinWidth=500,WindowStartupLocation=WindowStartupLocation.CenterOwner };
        var body=new DockPanel { Margin=new Thickness(16) };
        dialog.Content=body;
        var list=new ListBox { DisplayMemberPath="Label",SelectedValuePath="Path" };
        var info=new TextBlock { Margin=new Thickness(0,0,0,10) };
        var actions=new WrapPanel { Margin=new Thickness(0,12,0,0) };
        DockPanel.SetDock(info,Dock.Top);
        DockPanel.SetDock(actions,Dock.Bottom);
        body.Children.Add(info);body.Children.Add(actions);body.Children.Add(list);
        void Reload()
        {
            var files=new DirectoryInfo(Profile.BackupDir).GetFiles("*.json")
                .OrderByDescending(f=>f.LastWriteTimeUtc)
                .Select(f=>new { Path=f.FullName,Label=$"{f.LastWriteTime:dd.MM.yyyy HH:mm:ss}    ·    {f.Name}    ·    {Math.Ceiling(f.Length/1024d)} KB" }).ToArray();
            list.ItemsSource=files;
            list.SelectedIndex=files.Length==0 ? -1 : 0;
            info.Text=files.Length==0 ? UiText.Get("Nie masz jeszcze kopii zapasowych.") : UiText.Format("Liczba kopii: {files.Length}    ·    Najnowsze na górze", "Liczba kopii: {0}    ·    Najnowsze na górze", files.Length);
        }
        var restore=Btn(UiText.Get("Przywróć do podglądu"),()=>{
            if(list.SelectedValue is not string path) return;
            var saved=Profile.Read(path);
            dialog.Close();
            LoadDraft(saved);
        });
        var remove=Btn(UiText.Get("Usuń…"),()=>{
            if(list.SelectedValue is string path &&
                MessageBox.Show(dialog,UiText.Get("Trwale usunąć kopię „")+Path.GetFileName(path)+"”?",UiText.Get("Usuwanie kopii"),MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes)
            {
                File.Delete(path);
                Reload();
            }
        });
        list.SelectionChanged+=(_,_)=>restore.IsEnabled=remove.IsEnabled=list.SelectedIndex>=0;
        actions.Children.Add(Btn(UiText.Get("Utwórz kopię"),()=>{draft.Save(Profile.BackupPath("Ręczna"));Reload();}));
        actions.Children.Add(restore);
        actions.Children.Add(remove);
        actions.Children.Add(Btn(UiText.Get("Otwórz folder"),()=>Open(Profile.BackupDir)));
        actions.Children.Add(Btn(UiText.Get("Zamknij"),()=>dialog.Close()));
        Reload();
        restore.IsEnabled=remove.IsEnabled=list.SelectedIndex>=0;
        dialog.ShowDialog();
    }
}

