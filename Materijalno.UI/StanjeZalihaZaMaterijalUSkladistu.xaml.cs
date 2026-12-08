using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Materijalno.UI
{
    /// <summary>
    /// Interaction logic for StanjeZalihaZaMaterijalUSkladistu.xaml
    /// </summary>
    public partial class StanjeZalihaZaMaterijalUSkladistu : UserControl
    {
        public StanjeZalihaZaMaterijalUSkladistu()
        {
            InitializeComponent();
        }
        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                (sender as UIElement)?.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
                e.Handled = true;
            }
        }

        private static DatePickerTextBox DateInput(DatePicker picker)
        {
            picker.ApplyTemplate();
            return picker.Template?.FindName("PART_TextBox", picker) as DatePickerTextBox;
        }

        private void DatePicker_Loaded(object sender, RoutedEventArgs e)
        {
            var input = DateInput((DatePicker)sender);
            if (input == null) return;
            input.MaxLength = 10;
            input.PreviewTextInput -= DateInput_PreviewTextInput;
            input.PreviewTextInput += DateInput_PreviewTextInput;
            input.GotKeyboardFocus -= DateInput_GotKeyboardFocus;
            input.GotKeyboardFocus += DateInput_GotKeyboardFocus;
            DataObject.RemovePastingHandler(input, DateInput_Pasting);
            DataObject.AddPastingHandler(input, DateInput_Pasting);
        }

        private void DateInput_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            ((DatePickerTextBox)sender).SelectAll();
        }

        private static bool IsDateDigit(char value) => value >= '0' && value <= '9';

        private static void SetDateDigits(DatePickerTextBox input, string digits, int digitCaret)
        {
            var text = new StringBuilder();
            for (int i = 0; i < digits.Length; i++)
            {
                text.Append(digits[i]);
                if (i == 1 || i == 3) text.Append('.');
            }
            input.Text = text.ToString();
            int caret = digitCaret + (digitCaret >= 2 ? 1 : 0) + (digitCaret >= 4 ? 1 : 0);
            input.CaretIndex = Math.Min(caret, input.Text.Length);
        }

        private static void InsertDateDigits(DatePickerTextBox input, string incoming)
        {
            string text = input.Text ?? "";
            int before = text.Take(input.SelectionStart).Count(IsDateDigit);
            int selected = text.Skip(input.SelectionStart).Take(input.SelectionLength).Count(IsDateDigit);
            string digits = new string(text.Where(IsDateDigit).ToArray());
            string edited = digits.Remove(before, selected).Insert(before, incoming);
            if (edited.Length <= 8) SetDateDigits(input, edited, before + incoming.Length);
        }

        private void DateInput_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = true;
            if (!string.IsNullOrEmpty(e.Text) && e.Text.All(IsDateDigit))
                InsertDateDigits((DatePickerTextBox)sender, e.Text);
        }

        private void DateInput_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            e.CancelCommand();
            var text = e.DataObject.GetData(DataFormats.UnicodeText) as string
                ?? e.DataObject.GetData(DataFormats.Text) as string;
            if (string.IsNullOrWhiteSpace(text) || text.Any(c => !IsDateDigit(c) && c != '.' && c != '/' && c != '-' && !char.IsWhiteSpace(c))) return;
            InsertDateDigits((DatePickerTextBox)sender, new string(text.Where(IsDateDigit).ToArray()));
        }

        private void DatePicker_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var picker = (DatePicker)sender;
            var input = DateInput(picker);
            if (input == null || !input.IsKeyboardFocusWithin) return;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                e.Handled = true;
                string text = input.Text ?? "";
                string digits = new string(text.Where(IsDateDigit).ToArray());
                int before = text.Take(input.SelectionStart).Count(IsDateDigit);
                int selected = text.Skip(input.SelectionStart).Take(input.SelectionLength).Count(IsDateDigit);
                int removeAt = before, count = selected;
                if (count == 0 && e.Key == Key.Back && before > 0) { removeAt = before - 1; count = 1; }
                else if (count == 0 && e.Key == Key.Delete && before < digits.Length) count = 1;
                if (count > 0) SetDateDigits(input, digits.Remove(removeAt, count), removeAt);
                return;
            }
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            DateTime date;
            var binding = picker.GetBindingExpression(DatePicker.SelectedDateProperty);
            if (!DateTime.TryParseExact((input.Text ?? "").Trim().TrimEnd('.'), "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                if (binding != null) Validation.MarkInvalid(binding, new ValidationError(new ExceptionValidationRule(), binding, "Unesite ispravan datum u formatu dd.MM.yyyy.", null));
                picker.ToolTip = "Unesite ispravan datum u formatu dd.MM.yyyy.";
                return;
            }
            if (binding != null) Validation.ClearInvalid(binding);
            picker.ClearValue(ToolTipProperty);
            picker.SetCurrentValue(DatePicker.SelectedDateProperty, date.Date);
            binding?.UpdateSource();
            btnPrikazi.Focus();
        }

        private void datOd_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {

        }

        private void datDo_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
