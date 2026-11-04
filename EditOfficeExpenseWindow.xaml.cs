using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Collections.Generic;

namespace SimpleAccountingAppNew
{
    public partial class EditOfficeExpenseWindow : Window
    {
        public OfficeExpense EditedOfficeExpense { get; private set; }

        public EditOfficeExpenseWindow(OfficeExpense officeExpense)
        {
            InitializeComponent();
            EditedOfficeExpense = officeExpense; // Keep a reference to the original object

            // تهيئة ComboBoxes
            CategoryComboBox.ItemsSource = new List<string> { "رواتب الموظفين", "إيجار", "فواتير (كهرباء، مياه، إنترنت)", "لوازم مكتبية", "صيانة", "نفقات تسويق", "ضرائب ورسوم", "أخرى" };
            PaymentMethodComboBox.ItemsSource = new List<string> { "كاش", "فيزا", "محفظة", "عهدة", "تحويل بنكي" };

            // Populate fields with current transaction data
            DescriptionTextBox.Text = officeExpense.Description;
            AmountTextBox.Text = officeExpense.Amount.ToString();
            DatePicker.SelectedDate = officeExpense.Date;
            NotesTextBox.Text = officeExpense.Notes;
            CategoryComboBox.SelectedValue = officeExpense.Category;
            PaymentMethodComboBox.SelectedValue = officeExpense.PaymentMethod;
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(DescriptionTextBox.Text) || string.IsNullOrWhiteSpace(AmountTextBox.Text) || DatePicker.SelectedDate == null || CategoryComboBox.SelectedItem == null || PaymentMethodComboBox.SelectedItem == null)
            {
                MessageBox.Show("الرجاء إدخال جميع البيانات المطلوبة.", "بيانات ناقصة", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(AmountTextBox.Text, out decimal amount))
            {
                MessageBox.Show("الرجاء إدخال مبلغ صحيح.", "خطأ في الإدخال", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Update the original object directly
            EditedOfficeExpense.Description = DescriptionTextBox.Text;
            EditedOfficeExpense.Amount = amount;
            EditedOfficeExpense.Date = DatePicker.SelectedDate.Value;
            EditedOfficeExpense.Notes = NotesTextBox.Text;
            EditedOfficeExpense.Category = CategoryComboBox.SelectedValue?.ToString() ?? "أخرى"; // استخدام ?. و ?? للتعامل مع null
            EditedOfficeExpense.PaymentMethod = PaymentMethodComboBox.SelectedValue?.ToString() ?? "كاش"; // استخدام ?. و ?? للتعامل مع null

            DialogResult = true; // Indicate success
            this.Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false; // Indicate cancellation
            this.Close();
        }

        private void AmountTextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // استخدام char.IsDigit و string.Contains(char) لتحسين الأداء وتجنب التحذير
            // استخدام StringComparison.Ordinal للحصول على مقارنة غير حساسة للثقافة
            e.Handled = !e.Text.All(c => char.IsDigit(c) || (c == '.' && !((TextBox)sender).Text.Contains('.', StringComparison.Ordinal)));
        }
    }
}
