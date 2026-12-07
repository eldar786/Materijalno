using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Materijalno;
using Materijalno.Model;
using Microsoft.Win32;
using Materijalno.ViewModel.Services;

namespace Materijalno.ViewModel
{
    public class GlavniViewModel : ObservableObject
    {
        ApplicationViewModel _avm;
        private object _odabraniVM;

        private readonly Materijalno.Model.Services.ApplicationUser _user = Materijalno.Model.Services.UserSession.CurrentUser;
        public bool IsAdmin => _user != null && _user.IsAdmin;
        public string CurrentUserName => _user?.Name ?? string.Empty;

        private ICommand CreateAdminCommand(Action openPage)
        {
            return new RelayCommand(() =>
            {
                if (IsAdmin) _navigationGuard.TryNavigate(openPage);
            }, () => IsAdmin);
        }

        private readonly PrometNavigationGuard _navigationGuard = new PrometNavigationGuard(message =>
            MessageBox.Show(message, "Nedovršen unos prometa", MessageBoxButton.OK, MessageBoxImage.Warning));

        private ICommand CreateMenuCommand(Action openPage)
        {
            // Check before constructing another ViewModel, which may reset entry state.
            return new RelayCommand(() => _navigationGuard.TryNavigate(openPage));
        }

        private object _odabraniVMW;

        public ICommand SifarnikSkladistaCommand { get; set; }
        public ICommand GlavniCommand { get; set; }
        public ICommand ZaduzenjeCommand { get; set; }
        public ICommand PostavkaNovogPocetnogStanjaCommand { get; set; }
        public ICommand PocetnoStanjePrviPutCommand { get; set; }
        public ICommand StampanjeInventurnihZalihaCommand { get; set; }
        public ICommand UnosInventurnogStanjaCommand { get; set; }
        public ICommand NaloziZaFinansijePrintanjeNalogaCommand { get; set; }
        public ICommand PovratMaterijalaCommand { get; set; }
        public ICommand IzlazMaterijalaCommand { get; set; }
        public ICommand MedjuskladisnicaCommand { get; set; }
        public ICommand UlazMaterijalaCommand { get; set; }
        public ICommand SifarnikMaterijalSkladisteKontoCommand { get; set; }
        public ICommand SifarnikMaterijalaCommand { get; set; }
        public ICommand SifarnikKontaCommand { get; set; }
        public ICommand DnevnikCommand { get; set; }
        public ICommand CentralniMagacinCommand { get; set; }
        public ICommand ZaduzenjeProdavniceCommand { get; set; }
        public ICommand NaloziMedjuskladisnicaCommand { get; set; }
        public ICommand PovratUSkladisteCommand { get; set; }
        public ICommand StampanjeInventurnihListicaCommand { get; set; }
        public ICommand AnalitickaKarticaCommand { get; set; }
        public ICommand RekapitulacijaZalihaCommand { get; set; }
        public ICommand RekapitulacijaTroskovaCommand { get; set; }
        public ICommand PoKontimaIKalkulacijamaCommand { get; set; }
        public ICommand ZaJednuKalkulacijuPregledUlazaCommand { get; set; }
        public ICommand ZaSveKalkulacijePregledUlazaCommand { get; set; }
        public ICommand ZaSveKalkulacijePregledIzlazaCommand { get; set; }
        public ICommand PoKontimaINalozimaZaSvaSkladistaCommand { get; set; }
        public ICommand PoKontimaIRadnimNalozimaCommand { get; set; }
        public ICommand PoKontimaCommand { get; set; }
        public ICommand ZaSvaSkladistaCommand { get; set; }
        public ICommand ZaSkladisteStanjeZalihaCommand { get; set; }
        public ICommand ZaMaterijalUSkladistuCommand { get; set; }
        public ICommand ZaSkladisteMedjuskladisniceCommand { get; set; }
        public ICommand MedjuskladisniceSveCommand { get; set; }
        public ICommand MedjuskladisniceJednaCommand { get; set; }
        public ICommand ZaJednuKalkulacijuPregledIzlazaCommand { get; set; }
        public ICommand ArhivaCommand { get; set; }

        public GlavniViewModel(ApplicationViewModel avm)
        {
            _avm = avm;
            _avm.OdabraniVM = this;

            SifarnikSkladistaCommand = CreateMenuCommand(OtvoriSifarnikSkladista);
            GlavniCommand = CreateMenuCommand(OtvoriGlavni);
        }

        public GlavniViewModel()
        {
            SifarnikSkladistaCommand = CreateMenuCommand(OtvoriSifarnikSkladista);
            ZaduzenjeCommand = CreateMenuCommand(OtvoriZaduzenje);
            PostavkaNovogPocetnogStanjaCommand = CreateAdminCommand(OtvoriPostavkaNovogPocetnogStanja);
            PocetnoStanjePrviPutCommand = CreateAdminCommand(OtvoriPocetnoStanjePrviPut);
            StampanjeInventurnihZalihaCommand = CreateMenuCommand(OtvoriStampanjeInventurnihZaliha);
            UnosInventurnogStanjaCommand = CreateMenuCommand(OtvoriUnosInventurnogStanja);
            NaloziZaFinansijePrintanjeNalogaCommand = CreateMenuCommand(OtvoriNaloziZaFinansijePrintanjeNaloga);
            StampanjeInventurnihListicaCommand = CreateMenuCommand(OtvoriStampanjeInventurnihListica);
            PovratUSkladisteCommand = CreateMenuCommand(OtvoriPovratUSkladiste);
            NaloziMedjuskladisnicaCommand = CreateMenuCommand(OtvoriNaloziMedjuskladisnice);
            ZaduzenjeProdavniceCommand = CreateMenuCommand(OtvoriZaduzenjeProdavnice);
            CentralniMagacinCommand = CreateMenuCommand(OtvoriCentralniMagacin);
            PovratMaterijalaCommand = CreateMenuCommand(OtvoriPovratMaterijala);
            IzlazMaterijalaCommand = CreateMenuCommand(OtvoriIzlazMaterijala);
            MedjuskladisnicaCommand = CreateMenuCommand(OtvoriMedjuskladisnica);
            UlazMaterijalaCommand = CreateMenuCommand(OtvoriUlazMaterijala);
            SifarnikMaterijalSkladisteKontoCommand = CreateMenuCommand(OtvoriSifarnikMaterijalSkladisteKonto);
            SifarnikMaterijalaCommand = CreateMenuCommand(OtvoriSifarnikMaterijala);
            SifarnikKontaCommand = CreateMenuCommand(OtvoriSifarnikKonta);
            AnalitickaKarticaCommand = CreateMenuCommand(OtvoriAnalitickaKartica);
            DnevnikCommand = CreateMenuCommand(OtvoriDnevnik);
            RekapitulacijaZalihaCommand = CreateMenuCommand(OtvoriRekapitulacijaZaliha);
            RekapitulacijaTroskovaCommand = CreateMenuCommand(OtvoriRekapitulacijaTroskova);
            PoKontimaIKalkulacijamaCommand = CreateMenuCommand(OtvoriPoKontimaIKalkulacijama);
            ZaJednuKalkulacijuPregledUlazaCommand = CreateMenuCommand(OtvoriZaJednuKalkulacijuPregledUlaza);
            ZaSveKalkulacijePregledUlazaCommand = CreateMenuCommand(OtvoriZaSveKalkulacijePregledUlaza);
            ZaSveKalkulacijePregledIzlazaCommand = CreateMenuCommand(OtvoriZaSveKalkulacijePregledIzlaza);
            PoKontimaINalozimaZaSvaSkladistaCommand = CreateMenuCommand(OtvoriPoKontimaINalozimaZaSvaSkladista);
            PoKontimaIRadnimNalozimaCommand = CreateMenuCommand(OtvoriPoKontimaIRadnimNalozima);
            PoKontimaCommand = CreateMenuCommand(OtvoriPoKontima);
            ZaSvaSkladistaCommand = CreateMenuCommand(OtvoriZaSvaSkladista);
            ZaSkladisteStanjeZalihaCommand = CreateMenuCommand(OtvoriZaSkladisteStanjeZaliha);
            ZaMaterijalUSkladistuCommand = CreateMenuCommand(OtvoriZaMaterijalUSkladistu);
            ZaSkladisteMedjuskladisniceCommand = CreateMenuCommand(OtvoriZaSkladisteMedjuskladisnice);
            MedjuskladisniceSveCommand = CreateMenuCommand(OtvoriMedjuskladisniceSve);
            MedjuskladisniceJednaCommand = CreateMenuCommand(OtvoriMedjuskladisniceJedna);
            ZaJednuKalkulacijuPregledIzlazaCommand = CreateMenuCommand(OtvoriZaJednuKalkulacijuPregledIzlaza);
            ArhivaCommand = CreateAdminCommand(Arhiva);

        }

        public void OtvoriSifarnikSkladista()
        {
            OdabraniVM = new SifarnikSkladistaViewModel(this);
        }

        public void OtvoriPostavkaNovogPocetnogStanja()
        {
            if (!IsAdmin) return;
            OdabraniVM = new PostavkaNovogPocetnogstanjaViewModel(this);
        }

        public void OtvoriStampanjeInventurnihZaliha()
        {
            OdabraniVM = new StampanjeInventurnihZalihaViewModel(this);
        }

        public void OtvoriUnosInventurnogStanja()
        {
            OdabraniVM = new UnosInventurnogStanjaViewModel(this);
        }

        public void OtvoriZaduzenje()
        {

        }

        public void OtvoriNaloziZaFinansijePrintanjeNaloga()
        {
            OdabraniVM = new NaloziZaFinansijePrintanjeNalogaViewModel(this);
        }
        public void OtvoriMedjuskladisnica()
        {
            OdabraniVM = new MedjuskladisnicaViewModel(this);
        }
        public void OtvoriUlazMaterijala()
        {
            OdabraniVM = new UlazMaterijalaViewModel(this);
        }
        public void OtvoriSifarnikMaterijalSkladisteKonto()
        {
            OdabraniVM = new SifarnikMaterijalSkladisteKontoViewModel(this);
        }

        public void OtvoriRekapitulacijaTroskova()
        {
            OdabraniVM = new RekapitulacijaTroskovaViewModel(this);
        }
        public void OtvoriSifarnikMaterijala()
        {
            OdabraniVM = new SifarnikMaterijalaViewModel(this);
        }
        public void OtvoriSifarnikKonta()
        {
            OdabraniVM = new SifarnikKontaViewModel(this);
        }

        public void OtvoriAnalitickaKartica()
        {
            OdabraniVM = new AnalitickaKarticaViewModel(this);
        }
        public void OtvoriDnevnik()
        {
            OdabraniVM = new DnevnikViewModel(this);
        }

        public void OtvoriRekapitulacijaZaliha()
        {
            OdabraniVM = new RekapitulacijaZalihaViewModel(this);
        }

        public void OtvoriIzlazMaterijala()
        {
            OdabraniVM = new IzlazMaterijalaViewModel(this);
        }

        public void OtvoriPovratMaterijala()
        {
            OdabraniVM = new PovratMaterijalaViewModel(this);
        }

        public void OtvoriCentralniMagacin()
        {
            OdabraniVM = new CentralniMagacinViewModel(this);
            //nisam uradila comit all and push
        }

        public void OtvoriNaloziMedjuskladisnice()
        {
            OdabraniVM = new NaloziMedjuskladisnicaViewModel(this);
        }

        public void OtvoriPovratUSkladiste()
        {
            OdabraniVM = new PovratUSkladisteViewModel(this);
        }

        public void OtvoriGlavni()
        {
            OdabraniVM = new GlavniViewModel(_avm);
        }

        public void OtvoriPocetnoStanjePrviPut()
        {
            if (!IsAdmin) return;
            OdabraniVM = new PocetnoStanjePrviPutViewModel(this);
        }

        public void OtvoriStampanjeInventurnihListica()
        {
            OdabraniVM = new StampanjeInventurnihListicaViewModel(this);
        }

        public void OtvoriZaduzenjeProdavnice()
        {
            OdabraniVM = new NaloziZaduzenjeProdavniceViewModel(this);
        } 
        
        public void OtvoriZaJednuKalkulacijuPregledUlaza()
        {
            OdabraniVM = new PregledUlazaZaJednuKalkulacijuViewModel(this);
        }

        public void OtvoriZaSveKalkulacijePregledUlaza()
        {
            OdabraniVM = new PregledUlazaZaSveKalkulacijeViewModel(this);
        }
        
        public void OtvoriPoKontimaIKalkulacijama()
        {
            OdabraniVM = new PregledUlazaPoKontimaiKalkulacijamaViewModel(this);
        }
        
        public void OtvoriZaSveKalkulacijePregledIzlaza()
        {
            OdabraniVM = new PregledIzlazaZaSveKalkulacijeViewModel(this);
        }
        
        public void OtvoriPoKontimaINalozimaZaSvaSkladista()
        {
            OdabraniVM = new PregledTroskovaPoKontimaINalozimaZaSvaSkladistaViewModel(this);
        }
        public void OtvoriPoKontimaIRadnimNalozima()
        {
            OdabraniVM = new PregledTroskovaPoKontimaIRadnimNalozimaViewModel(this);
        }
        public void OtvoriPoKontima()
        {
            OdabraniVM = new PregledTroskovaPoKontimaViewModel(this);
        }
        public void OtvoriZaSvaSkladista()
        {
            OdabraniVM = new StanjeZalihaZaSvaSkladistaViewModel(this);
        }
        
        public void OtvoriZaSkladisteStanjeZaliha()
        {
            OdabraniVM = new StanjeZalihaZaSkladisteViewModel(this);
        }
        
        public void OtvoriZaMaterijalUSkladistu()
        {
            OdabraniVM = new StanjeZalihaZaMaterijalUSkladistuViewModel(this);
        }
        
        public void OtvoriZaSkladisteMedjuskladisnice()
        {
            OdabraniVM = new MedjuskladisniceZaSkladisteViewModel(this);
        }
        
        public void OtvoriMedjuskladisniceSve()
        {
            OdabraniVM = new MedjuskladisniceSveViewModel(this);
        }

        public void OtvoriMedjuskladisniceJedna()
        {
            OdabraniVM = new MedjuskladisniceJednaViewModel(this);
        }
            
        public void OtvoriZaJednuKalkulacijuPregledIzlaza()
        {
            OdabraniVM = new PregledIzlazaZaJednuKalkulacijuViewModel(this);
        }
        public void Arhiva()
        {
            if (!IsAdmin) return;
            if (MessageBox.Show("Napraviti rezervnu kopiju trenutne Fox SQL baze?", "Arhiva", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                using (var connection = new SqlConnection(Materijalno.Model.Services.DatabaseConfiguration.MaterialConnectionString))
                {
                    connection.Open();
                    string directory;
                    using (var cmd = new SqlCommand("SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'))", connection)) directory = Convert.ToString(cmd.ExecuteScalar());
                    if (string.IsNullOrWhiteSpace(directory)) throw new InvalidOperationException("SQL Server nema podešenu lokaciju rezervnih kopija.");
                    string file = Path.Combine(directory, connection.Database + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".bak");
                    string database = connection.Database.Replace("]", "]]");
                    using (var cmd = new SqlCommand("BACKUP DATABASE [" + database + "] TO DISK=@path WITH COPY_ONLY,CHECKSUM", connection))
                    { cmd.Parameters.AddWithValue("@path", file); cmd.CommandTimeout = 300; cmd.ExecuteNonQuery(); }
                    MessageBox.Show("Rezervna kopija je sačuvana na SQL serveru:\n" + file, "Arhiva", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Arhiva", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        public object OdabraniVM
        {

            get { return _odabraniVM; }

            set
            {
                if (!IsAdmin && (value is PocetnoStanjePrviPutViewModel || value is PostavkaNovogPocetnogstanjaViewModel)) return;
                _odabraniVM = value;
                _navigationGuard.TrackPage(value);
                OnPropertyChanged("OdabraniVM");
            }

        }

        public object OdabraniVMW
        {

            get { return _odabraniVMW; }

            set
            {
                _odabraniVMW = value;
                OnPropertyChanged("OdabraniVMW");
            }

        }

        public ApplicationViewModel AVM
        {

            get { return _avm; }

            set
            {
                _avm = value;
                OnPropertyChanged("AVM");
            }

        }
    }
}
