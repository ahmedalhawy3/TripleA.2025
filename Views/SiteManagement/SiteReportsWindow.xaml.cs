// SiteReportsWindow.xaml.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Models.SiteManagement;
using SimpleAccountingAppNew.Services.SiteManagement;

namespace SimpleAccountingAppNew.Views.SiteManagement
{
    public partial class SiteReportsWindow : Window
    {
        private readonly AppDbContext _context;
        private readonly SiteAttachmentService _attachmentService;
        private SiteProject? _preselectedProject;

        public SiteReportsWindow(SiteProject? project = null)
        {
            InitializeComponent();
            _context = new AppDbContext();
            _attachmentService = new SiteAttachmentService(_context);
            _preselectedProject = project;
            LoadProjects();
        }

        private void LoadProjects()
        {
            try
            {
                var projects = _context.SiteProjects
                    .Where(p => !p.IsArchived)
                    .OrderBy(p => p.ProjectName)
                    .ToList();

                ProjectComboBox.ItemsSource = projects;

                // إذا تم تحديد مشروع مسبقاً، اختره
                if (_preselectedProject != null)
                {
                    ProjectComboBox.SelectedItem = projects.FirstOrDefault(p => p.Id == _preselectedProject.Id);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في تحميل المشاريع: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateReportButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProjectComboBox.SelectedItem == null)
            {
                MessageBox.Show("الرجاء اختيار مشروع", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (ReportTypeComboBox.SelectedItem == null)
            {
                MessageBox.Show("الرجاء اختيار نوع التقرير", "تنبيه", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var project = ProjectComboBox.SelectedItem as SiteProject;
            var selectedItem = ReportTypeComboBox.SelectedItem as ComboBoxItem;
            var reportType = selectedItem?.Tag?.ToString();

            try
            {
                switch (reportType)
                {
                    case "Client":
                        GenerateClientReport(project);
                        break;
                    case "Project":
                        GenerateProjectReport(project);
                        break;
                    case "Stages":
                        GenerateStagesReport(project);
                        break;
                    case "DailyLogs":
                        GenerateDailyLogsReport(project);
                        break;
                    default:
                        MessageBox.Show("نوع التقرير غير مدعوم", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في إنشاء التقرير: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateClientReport(SiteProject project)
        {
            try
            {
                var reportService = new SiteReportService(_context, _attachmentService);
                byte[] fileBytes;
                string filter;
                string extension;
                string formatName;

                // تحديد التنسيق المختار
                if (WordRadioButton.IsChecked == true)
                {
                    fileBytes = reportService.GenerateClientReportWord(
                        project.Id,
                        IncludeAttachmentsCheckBox.IsChecked == true,
                        IncludeNotesCheckBox.IsChecked == true,
                        IncludeDailyLogsCheckBox.IsChecked == true,
                        IncludeFinancialCheckBox.IsChecked == true
                    );
                    filter = "Word Documents (*.docx)|*.docx";
                    extension = ".docx";
                    formatName = "Word";
                }
                else if (ExcelRadioButton.IsChecked == true)
                {
                    fileBytes = reportService.GenerateClientReportExcel(
                        project.Id,
                        IncludeAttachmentsCheckBox.IsChecked == true,
                        IncludeNotesCheckBox.IsChecked == true,
                        IncludeDailyLogsCheckBox.IsChecked == true,
                        IncludeFinancialCheckBox.IsChecked == true
                    );
                    filter = "Excel Files (*.xlsx)|*.xlsx";
                    extension = ".xlsx";
                    formatName = "Excel";
                }
                else // PDF
                {
                    fileBytes = reportService.GenerateClientReport(
                        project.Id,
                        IncludeAttachmentsCheckBox.IsChecked == true,
                        IncludeNotesCheckBox.IsChecked == true,
                        IncludeDailyLogsCheckBox.IsChecked == true,
                        IncludeFinancialCheckBox.IsChecked == true,
                        "pdf"
                    );
                    filter = "PDF Files (*.pdf)|*.pdf";
                    extension = ".pdf";
                    formatName = "PDF";
                }

                // حفظ ملف
                var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                {
                    Filter = filter,
                    FileName = $"تقرير_عميل_{project.ProjectName.Replace(" ", "_")}_{DateTime.Now:yyyyMMdd_HHmmss}{extension}",
                    Title = "حفظ التقرير"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    File.WriteAllBytes(saveFileDialog.FileName, fileBytes);
                    MessageBox.Show($"تم إنشاء التقرير بصيغة {formatName} بنجاح!", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // فتح الملف
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = saveFileDialog.FileName,
                        UseShellExecute = true
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في إنشاء التقرير: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateProjectReport(SiteProject project)
        {
            MessageBox.Show("جاري إنشاء تقرير المشروع...\n\nهذه الميزة قيد التطوير", 
                "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void GenerateStagesReport(SiteProject project)
        {
            var stages = _context.SiteProjectStages
                .Where(s => s.ProjectId == project.Id)
                .OrderBy(s => s.SortOrder)
                .ToList();

            MessageBox.Show($"عدد المراحل: {stages.Count}\n\nهذه الميزة قيد التطوير", 
                "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void GenerateDailyLogsReport(SiteProject project)
        {
            var dailyLogs = _context.SiteDailyLogs
                .Where(dl => dl.ProjectId == project.Id)
                .OrderByDescending(dl => dl.LogDate)
                .ToList();

            MessageBox.Show($"عدد اليوميات: {dailyLogs.Count}\n\nهذه الميزة قيد التطوير", 
                "تنبيه", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
