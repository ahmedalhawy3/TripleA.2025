using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Models.SiteManagement;
using SimpleAccountingAppNew.Services.SiteManagement;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace SimpleAccountingAppNew.Views.SiteManagement
{
    public partial class SiteProjectDetailsWindow : Window
    {
        private readonly AppDbContext _context;
        private readonly SiteProjectService _projectService;
        private readonly SiteStageService _stageService;
        private readonly SiteDailyLogService _dailyLogService;
        private readonly SiteAttachmentService _attachmentService;
        private SiteProject _project = null!;
        private int _projectId;

        public SiteProjectDetailsWindow(int projectId)
        {
            InitializeComponent();
            _context = new AppDbContext();
            _projectService = new SiteProjectService(_context);
            _stageService = new SiteStageService(_context);
            _dailyLogService = new SiteDailyLogService(_context);
            _attachmentService = new SiteAttachmentService(_context);
            _projectId = projectId;

            Loaded += SiteProjectDetailsWindow_Loaded;
        }

        private async void SiteProjectDetailsWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadProjectAsync();
        }

        private async Task LoadProjectAsync()
        {
            try
            {
                _project = await _projectService.GetProjectByIdAsync(_projectId);
                if (_project == null)
                {
                    MessageBox.Show("المشروع غير موجود", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }

                // تحديث معلومات الرأس
                ProjectNameText.Text = _project.ProjectName;
                ProjectCodeText.Text = _project.ProjectCode;
                ClientNameText.Text = _project.Client.OwnerName;
                StatusText.Text = _project.Status;
                ProgressText.Text = $"{_project.ProgressPercentage:F1}%";
                EngineerText.Text = _project.ResponsibleEngineer?.Name ?? "غير محدد";

                // تحديث ملخص المشروع
                SummaryProgressText.Text = $"{_project.ProgressPercentage:F1}%";
                SummaryProgressBar.Value = (double)_project.ProgressPercentage;

                if (_project.PlannedStartDate.HasValue && _project.PlannedEndDate.HasValue)
                {
                    var plannedDuration = (_project.PlannedEndDate.Value - _project.PlannedStartDate.Value).Days;
                    PlannedDurationText.Text = $"{plannedDuration} يوم";
                }

                // تحديث إحصائيات المراحل
                var completedStages = _project.Stages.Count(s => s.Status == "مكتملة");
                var inProgressStages = _project.Stages.Count(s => s.Status == "قيد التنفيذ");
                var delayedStages = _project.Stages.Count(s => _stageService.CalculateStageDelay(s) > 0);

                CompletedStagesText.Text = completedStages.ToString();
                InProgressStagesText.Text = inProgressStages.ToString();
                DelayedStagesText.Text = delayedStages.ToString();

                PlannedEndDateText.Text = _project.PlannedEndDate?.ToString("yyyy-MM-dd") ?? "—";
                LastUpdatedText.Text = _project.UpdatedAt?.ToString("yyyy-MM-dd HH:mm") ?? "—";

                // تحميل المراحل
                StagesItemsControl.ItemsSource = _project.Stages.OrderBy(s => s.SortOrder).ToList();

                // تحميل اليوميات
                var dailyLogs = await _dailyLogService.GetProjectDailyLogsAsync(_projectId);
                DailyLogsItemsControl.ItemsSource = dailyLogs;

                // تحميل المرفقات
                var attachments = await _attachmentService.GetProjectAttachmentsAsync(_projectId);
                AttachmentsItemsControl.ItemsSource = attachments;

                // تحميل الملاحظات
                NotesItemsControl.ItemsSource = _project.Notes.OrderByDescending(n => n.CreatedAt).ToList();

                // تحميل سجل التعديلات
                AuditLogsItemsControl.ItemsSource = _project.AuditLogs.OrderByDescending(a => a.PerformedAt).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ في تحميل المشروع: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void StartStageButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int stageId)
            {
                try
                {
                    await _stageService.StartStageAsync(stageId);
                    await LoadProjectAsync();
                    MessageBox.Show("تم بدء المرحلة بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"خطأ: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void CompleteStageButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int stageId)
            {
                try
                {
                    await _stageService.CompleteStageAsync(stageId);
                    await LoadProjectAsync();
                    MessageBox.Show("تم إنهاء المرحلة بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"خطأ: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void PauseStageButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is int stageId)
            {
                try
                {
                    var reason = Microsoft.VisualBasic.Interaction.InputBox("سبب التوقف:", "توقف المرحلة", "");
                    if (!string.IsNullOrEmpty(reason))
                    {
                        await _stageService.PauseStageAsync(stageId, reason);
                        await LoadProjectAsync();
                        MessageBox.Show("تم تسجيل التوقف بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"خطأ: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void AddStageButton_Click(object sender, RoutedEventArgs e)
        {
            var addStageWindow = new AddStageWindow(_projectId);
            if (addStageWindow.ShowDialog() == true)
            {
                await LoadProjectAsync();
            }
        }

        private void AddFromTemplateButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("إضافة من قالب - قيد التطوير", "معلومات", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void AddDailyLogButton_Click(object sender, RoutedEventArgs e)
        {
            var addDailyLogWindow = new AddDailyLogWindow(_projectId);
            if (addDailyLogWindow.ShowDialog() == true)
            {
                await LoadProjectAsync();
            }
        }

        private async void AddAttachmentButton_Click(object sender, RoutedEventArgs e)
        {
            var addAttachmentWindow = new AddAttachmentWindow(_projectId);
            if (addAttachmentWindow.ShowDialog() == true)
            {
                await LoadProjectAsync();
            }
        }

        private async void AddNoteButton_Click(object sender, RoutedEventArgs e)
        {
            var addNoteWindow = new AddNoteWindow(_projectId);
            if (addNoteWindow.ShowDialog() == true)
            {
                await LoadProjectAsync();
            }
        }

        private async void EditButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new CreateSiteProjectWindow(_project);
            if (editWindow.ShowDialog() == true)
            {
                await LoadProjectAsync();
            }
        }

        private async void ArchiveButton_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("هل أنت متأكد من أرشفة هذا المشروع؟", "تأكيد", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _projectService.ArchiveProjectAsync(_projectId);
                    MessageBox.Show("تم أرشفة المشروع بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadProjectAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"خطأ: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void PrintReportButton_Click(object sender, RoutedEventArgs e)
        {
            // فتح نافذة التقارير مع تحديد المشروع الحالي
            var reportsWindow = new SiteReportsWindow();
            reportsWindow.Owner = this;
            reportsWindow.ShowDialog();
        }

        private void OpenAttachmentButton_Click(object sender, RoutedEventArgs e)
        {
            string? filePath = null;

            // محاولة الحصول على مسار الملف من أي عنصر
            if (sender is Button button && button.Tag is string buttonPath)
            {
                filePath = buttonPath;
            }
            else if (sender is Border border && border.Tag is string borderPath)
            {
                filePath = borderPath;
            }
            else if (sender is Image image && image.Tag is string imagePath)
            {
                filePath = imagePath;
            }

            if (!string.IsNullOrEmpty(filePath))
            {
                try
                {
                    if (System.IO.File.Exists(filePath))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = filePath,
                            UseShellExecute = true
                        });
                    }
                    else
                    {
                        MessageBox.Show("الملف غير موجود", "خطأ", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"خطأ في فتح الملف: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void DeleteAttachmentButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button != null && button.Tag is int attachmentId)
            {
                var result = MessageBox.Show("هل أنت متأكد من حذف هذا المرفق؟", "تأكيد الحذف", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        var attachment = await _context.SiteAttachments.FindAsync(attachmentId);
                        if (attachment != null)
                        {
                            // حذف الملف من القرص
                            if (System.IO.File.Exists(attachment.FilePath))
                            {
                                System.IO.File.Delete(attachment.FilePath);
                            }

                            // حذف من قاعدة البيانات
                            _context.SiteAttachments.Remove(attachment);
                            await _context.SaveChangesAsync();

                            MessageBox.Show("تم حذف المرفق بنجاح", "نجاح", MessageBoxButton.OK, MessageBoxImage.Information);
                            await LoadProjectAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"خطأ في حذف المرفق: {ex.Message}", "خطأ", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}
