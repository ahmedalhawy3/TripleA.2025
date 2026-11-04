using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Models;
using System;
using System.Media;
using System.Timers;
using System.Windows;

namespace SimpleAccountingAppNew.Services
{
    /// <summary>
    /// خدمة المجدولة للإشعارات - تعمل في الخلفية وتفحص دورياً
    /// </summary>
    public class NotificationSchedulerService : IDisposable
    {
        private readonly System.Timers.Timer _timer;
        private readonly NotificationService _notificationService;
        private readonly AppDbContext _context;
        private bool _isRunning;

        public NotificationSchedulerService()
        {
            _context = new AppDbContext();
            _notificationService = new NotificationService(_context);

            // الفحص كل دقيقة (60000 مللي ثانية) - للتجربة السريعة
            _timer = new System.Timers.Timer(60000); // 1 minute for testing
            _timer.Elapsed += OnTimerElapsed;
            _timer.AutoReset = true;
        }

        /// <summary>
        /// بدء تشغيل الخدمة
        /// </summary>
        public void Start()
        {
            if (!_isRunning)
            {
                _isRunning = true;
                _timer.Start();
                Console.WriteLine("Notification Scheduler Service Started");
            }
        }

        /// <summary>
        /// إيقاف تشغيل الخدمة
        /// </summary>
        public void Stop()
        {
            if (_isRunning)
            {
                _isRunning = false;
                _timer.Stop();
                Console.WriteLine("Notification Scheduler Service Stopped");
            }
        }

        /// <summary>
        /// الحدث عند انتهاء الوقت
        /// </summary>
        private void OnTimerElapsed(object? sender, ElapsedEventArgs e)
        {
            try
            {
                Console.WriteLine($"Running notification check at {DateTime.Now}");
                
                // Check scheduled reminders first
                var remindersToSend = _notificationService.CheckScheduledReminders();
                
                // عرض كل إشعار حان وقته فوراً
                foreach (var reminder in remindersToSend)
                {
                    PlayNotificationSound();
                    ShowSingleNotificationPopup(reminder);
                }
                
                // Check for auto-generated notifications
                var beforeCount = _context.Notifications.Count(n => !n.IsRead);
                _notificationService.CheckAndGenerateNotifications();
                var afterCount = _context.Notifications.Count(n => !n.IsRead);
                
                // If new notifications were generated, show summary popup
                if (afterCount > beforeCount)
                {
                    PlayNotificationSound();
                    ShowNotificationPopup(afterCount - beforeCount);
                }
                
                Console.WriteLine($"Notification check completed. Reminders sent: {remindersToSend.Count}, Auto notifications: {afterCount - beforeCount}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in notification scheduler: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Error in notification scheduler: {ex.Message}");
            }
        }

        /// <summary>
        /// تشغيل صوت الإشعار
        /// </summary>
        private void PlayNotificationSound()
        {
            try
            {
                // Play system notification sound
                SystemSounds.Exclamation.Play();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error playing notification sound: {ex.Message}");
            }
        }

        /// <summary>
        /// عرض رسالة منبثقة للإشعار الجديد
        /// </summary>
        private void ShowNotificationPopup(int unreadCount)
        {
            try
            {
                // Must use Dispatcher to show UI from timer thread
                Application.Current.Dispatcher.Invoke(() =>
                {
                    // الحصول على آخر إشعار غير مقروء
                    var latestNotification = _context.Notifications
                        .Where(n => !n.IsRead)
                        .OrderByDescending(n => n.CreatedAt)
                        .FirstOrDefault();

                    string title, message;
                    if (latestNotification != null)
                    {
                        title = latestNotification.Title;
                        message = latestNotification.Message;
                    }
                    else
                    {
                        title = "إشعار جديد";
                        message = unreadCount == 1 
                            ? "لديك إشعار جديد! اضغط على زر الإشعارات 🔔 لعرضه." 
                            : $"لديك {unreadCount} إشعارات غير مقروءة! اضغط على زر الإشعارات 🔔 لعرضها.";
                    }
                    
                    var toast = new ToastNotificationWindow(title, message);
                    toast.Show();
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error showing notification popup: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Error showing notification popup: {ex.Message}");
            }
        }

        /// <summary>
        /// عرض إشعار واحد محدد (للتذكيرات المجدولة)
        /// </summary>
        private void ShowSingleNotificationPopup(Notification notification)
        {
            try
            {
                // Must use Dispatcher to show UI from timer thread
                Application.Current.Dispatcher.Invoke(() =>
                {
                    var toast = new ToastNotificationWindow(notification.Title, notification.Message);
                    toast.Show();
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error showing single notification popup: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Error showing single notification popup: {ex.Message}");
            }
        }

        /// <summary>
        /// التخلص من الموارد
        /// </summary>
        public void Dispose()
        {
            _timer?.Dispose();
            _context?.Dispose();
        }
    }
}
