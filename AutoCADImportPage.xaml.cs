using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using SimpleAccountingAppNew.Services;

namespace SimpleAccountingAppNew
{
    public partial class AutoCADImportPage : Page
    {
        private AutoCADImportService _importService;
        private List<AutoCADImportService.QuantityItem>? _importedQuantities;

        public AutoCADImportPage()
        {
            InitializeComponent();
            _importService = new AutoCADImportService();
            CheckAutoCADStatus();
        }

        private void CheckAutoCADStatus()
        {
            bool isInstalled = _importService.IsAutoCADInstalled();
            if (isInstalled)
            {
                txtAutoCADStatus.Text = "AutoCAD: متصل ✓";
                txtAutoCADStatus.Foreground = System.Windows.Media.Brushes.Green;
            }
            else
            {
                txtAutoCADStatus.Text = "AutoCAD: غير مثبت ✗";
                txtAutoCADStatus.Foreground = System.Windows.Media.Brushes.Red;
                MessageBox.Show("AutoCAD غير مثبت على الجهاز. يجب تثبيت AutoCAD لاستخدام هذه الميزة.", 
                               "تنبيه", 
                               MessageBoxButton.OK, 
                               MessageBoxImage.Warning);
            }
        }

        private void btnBrowse_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "AutoCAD Files (*.dwg)|*.dwg|All Files (*.*)|*.*",
                Title = "اختر ملف DWG"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                txtFilePath.Text = openFileDialog.FileName;
            }
        }

        private async void btnImport_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFilePath.Text) || txtFilePath.Text == "لم يتم اختيار ملف")
            {
                MessageBox.Show("يرجى اختيار ملف DWG أولاً.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!File.Exists(txtFilePath.Text))
            {
                MessageBox.Show("الملف المحدد غير موجود.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!_importService.IsAutoCADInstalled())
            {
                MessageBox.Show("AutoCAD غير مثبت على الجهاز.", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                // Show progress
                borderProgress.Visibility = Visibility.Visible;
                borderResults.Visibility = Visibility.Collapsed;
                btnImport.IsEnabled = false;
                txtStatus.Text = "جاري الاستيراد من AutoCAD...";

                // Import quantities
                _importedQuantities = _importService.ImportQuantitiesFromDWG(txtFilePath.Text);

                // Show results
                dgQuantities.ItemsSource = _importedQuantities;
                borderResults.Visibility = Visibility.Visible;
                txtStatus.Text = $"تم استيراد {_importedQuantities.Count} عنصر بنجاح";

                // Hide progress
                borderProgress.Visibility = Visibility.Collapsed;
                btnImport.IsEnabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"حدث خطأ أثناء الاستيراد: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                borderProgress.Visibility = Visibility.Collapsed;
                btnImport.IsEnabled = true;
                txtStatus.Text = "فشل الاستيراد";
            }
        }

        private void btnExportToInvoice_Click(object sender, RoutedEventArgs e)
        {
            if (_importedQuantities == null || _importedQuantities.Count == 0)
            {
                MessageBox.Show("لا توجد كميات مستوردة للتصدير.", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show("سيتم ربط الكميات المستوردة بفاتورة شراء جديدة.\nهذه الميزة قيد التطوير.", 
                           "تنبيه", 
                           MessageBoxButton.OK, 
                           MessageBoxImage.Information);
            // TODO: Implement export to Purchase Invoice
        }
    }
}
