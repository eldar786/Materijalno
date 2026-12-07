using System;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Materijalno.Model.Services;
using Materijalno.UI;
using Materijalno.ViewModel;

// Runs only local authentication and WPF startup; never opens a database connection.
internal static class LoginRoleChecks
{
    private static int checks;
    private static void Check(bool value, string message)
    {
        checks++;
        if (!value) throw new Exception(message);
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var mode = args[0];
            var adminPassword = Environment.GetEnvironmentVariable("MATERIAL_TEST_ADMIN_PASSWORD");
            var userPassword = Environment.GetEnvironmentVariable("MATERIAL_TEST_USER_PASSWORD");
            Check(!string.IsNullOrEmpty(adminPassword) && !string.IsNullOrEmpty(userPassword), "Missing test credentials");
            UserSession.SignOut();
            Check(UserSession.CurrentUser == null, "Initial session must be empty");
            Check(!new GlavniViewModel().IsAdmin, "Unauthenticated user must not be admin");
            Check(!UserSession.TrySignIn(null, null), "Empty credentials accepted");
            Check(!UserSession.TrySignIn("Unknown", adminPassword), "Unknown user accepted");
            Check(!UserSession.TrySignIn("Admin", userPassword), "Wrong Admin password accepted");
            Check(!UserSession.TrySignIn("Mirsada", adminPassword), "Wrong Mirsada password accepted");
            Check(!UserSession.TrySignIn("Admin", adminPassword.ToLowerInvariant()), "Password must be case-sensitive");
            Check(!UserSession.TrySignIn("Admin", adminPassword + " "), "Password whitespace must not be trimmed");
            Check(UserSession.TrySignIn(" admin ", adminPassword), "Admin sign in failed");
            var admin = new GlavniViewModel();
            Check(admin.IsAdmin && admin.CurrentUserName == "Admin", "Admin role/name wrong");
            foreach (var command in new[] { admin.ArhivaCommand, admin.PocetnoStanjePrviPutCommand, admin.PostavkaNovogPocetnogStanjaCommand })
                Check(command.CanExecute(null), "Admin command disabled");
            // Never execute Admin Arhiva or any database-backed page in these tests.
            Check(UserSession.TrySignIn("mIrSaDa", userPassword), "Mirsada sign in failed");
            var user = new GlavniViewModel();
            Check(!user.IsAdmin && user.CurrentUserName == "Mirsada", "Mirsada role/name wrong");
            var sentinel = new object();
            user.OdabraniVM = sentinel;
            foreach (var command in new[] { user.ArhivaCommand, user.PocetnoStanjePrviPutCommand, user.PostavkaNovogPocetnogStanjaCommand })
            {
                Check(!command.CanExecute(null), "Mirsada command enabled");
                command.Execute(null);
                Check(ReferenceEquals(sentinel, user.OdabraniVM), "Blocked command navigated");
            }
            user.OtvoriPocetnoStanjePrviPut();
            user.OtvoriPostavkaNovogPocetnogStanja();
            user.Arhiva();
            Check(ReferenceEquals(sentinel, user.OdabraniVM), "Public restricted method navigated");
            foreach (var type in new[] { typeof(PocetnoStanjePrviPutViewModel), typeof(PostavkaNovogPocetnogstanjaViewModel) })
            {
                user.OdabraniVM = FormatterServices.GetUninitializedObject(type);
                Check(ReferenceEquals(sentinel, user.OdabraniVM), "Restricted page assigned directly");
            }
            foreach (var command in new[] { user.UlazMaterijalaCommand, user.IzlazMaterijalaCommand, user.MedjuskladisnicaCommand, user.PovratMaterijalaCommand, user.UnosInventurnogStanjaCommand, user.CentralniMagacinCommand, user.DnevnikCommand })
                Check(command.CanExecute(null), "Regular Mirsada command disabled");
            Check(!UserSession.TrySignIn("Mirsada", "incorrect") && UserSession.CurrentUser == null, "Failed sign in retained session");

            var app = new App();
            app.InitializeComponent();
            Check(app.StartupUri == null && app.ShutdownMode == ShutdownMode.OnExplicitShutdown, "Login must be the only startup window");
            int phase = 0;
            Exception error = null;
            DateTime deadline = DateTime.UtcNow.AddSeconds(30);
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            timer.Tick += (s, e) =>
            {
                try
                {
                    if (DateTime.UtcNow > deadline) throw new Exception("Startup test timed out");
                    var login = app.Windows.OfType<LoginWindow>().FirstOrDefault();
                    if (login != null && phase == 0)
                    {
                        Check(app.Windows.Count == 1, "Main window opened before login");
                        var name = (TextBox)login.FindName("UserNameBox");
                        var password = (PasswordBox)login.FindName("PasswordInput");
                        var button = (Button)login.FindName("SignInButton");
                        var message = (TextBlock)login.FindName("ErrorText");
                        if (mode == "admin")
                        {
                            var content = (FrameworkElement)login.Content;
                            content.UpdateLayout();
                            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(login.ActualWidth), (int)Math.Ceiling(login.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                            bitmap.Render(login);
                            var encoder = new PngBitmapEncoder();
                            encoder.Frames.Add(BitmapFrame.Create(bitmap));
                            using (var stream = File.Create(Path.Combine(Path.GetDirectoryName(args[1]), "login-preview.png"))) encoder.Save(stream);
                        }
                        Check(button.IsDefault, "Enter must submit sign in");
                        Check(name.IsKeyboardFocused, "Username must receive initial focus");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(!string.IsNullOrEmpty(message.Text), "Empty fields must show a message");
                        name.Text = "Admin";
                        password.Password = "incorrect";
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Check(login.IsVisible && UserSession.CurrentUser == null, "Wrong password opened application");
                        Check(password.Password.Length == 0 && password.IsKeyboardFocused, "Wrong password should clear and focus password");
                        if (mode == "cancel")
                        {
                            phase = 2;
                            login.Close();
                            return;
                        }
                        name.Text = mode == "admin" ? "Admin" : "Mirsada";
                        password.Password = mode == "admin" ? adminPassword : userPassword;
                        phase = 1;
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        return;
                    }
                    if (phase == 1 && app.MainWindow?.Content is GlavniView)
                    {
                        var view = (GlavniView)app.MainWindow.Content;
                        var vm = (GlavniViewModel)view.DataContext;
                        bool isAdmin = mode == "admin";
                        Check(vm.IsAdmin == isAdmin, "Startup role incorrect");
                        var expected = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                        Check(((Expander)view.FindName("PocetnoStanjeMenu")).Visibility == expected, "Opening balance menu visibility incorrect");
                        Check(((Button)view.FindName("arhivaBtn")).Visibility == expected, "Archive menu visibility incorrect");
                        Check(app.Windows.Count == 1, "Login window remained open");
                        Check(app.ShutdownMode == ShutdownMode.OnMainWindowClose, "Main close should exit application");
                        Check(app.MainWindow.Title.Contains(vm.CurrentUserName), "Signed-in name absent from window title");
                        phase = 2;
                        app.MainWindow.Close();
                    }
                }
                catch (Exception ex)
                {
                    error = ex;
                    timer.Stop();
                    app.Shutdown(1);
                }
            };
            timer.Start();
            app.Run();
            timer.Stop();
            if (error != null) throw error;
            Check(phase == 2, "Startup did not finish");
            Check(UserSession.CurrentUser == null, "Exit must clear session");
            File.WriteAllText(args[1], "{\"Passed\":true,\"Checks\":" + checks + ",\"Mode\":\"" + mode + "\",\"DatabaseAccessed\":false}");
            Console.WriteLine(mode + ": " + checks + " checks passed");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
