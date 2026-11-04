using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace SimpleAccountingAppNew.Services
{
    /// <summary>
    /// خدمة الإشعارات - مسؤولة عن توليد وإدارة الإشعارات
    /// </summary>
    public class NotificationService
    {
        private readonly AppDbContext _context;

        public NotificationService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// إنشاء إشعار جديد
        /// </summary>
        public Notification CreateNotification(
            string title,
            string message,
            NotificationType type,
            NotificationPriority priority = NotificationPriority.Medium,
            int? relatedEntityId = null,
            string? relatedEntityType = null,
            string? actionUrl = null,
            string? actionButtonText = null,
            string? targetUser = null)
        {
            var notification = new Notification
            {
                Title = title,
                Message = message,
                Type = type,
                Priority = priority,
                CreatedAt = DateTime.Now,
                RelatedEntityId = relatedEntityId,
                RelatedEntityType = relatedEntityType,
                ActionUrl = actionUrl,
                ActionButtonText = actionButtonText,
                TargetUser = targetUser
            };

            _context.Notifications.Add(notification);
            _context.SaveChanges();

            return notification;
        }

        /// <summary>
        /// الحصول على جميع الإشعارات (غير المقروءة أولاً)
        /// </summary>
        public List<Notification> GetAllNotifications()
        {
            return _context.Notifications
                .OrderByDescending(n => n.IsRead)
                .ThenByDescending(n => n.CreatedAt)
                .ToList();
        }

        /// <summary>
        /// الحصول على الإشعارات غير المقروءة
        /// </summary>
        public List<Notification> GetUnreadNotifications()
        {
            return _context.Notifications
                .Where(n => !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .ToList();
        }

        /// <summary>
        /// الحصول على عدد الإشعارات غير المقروءة
        /// </summary>
        public int GetUnreadCount()
        {
            return _context.Notifications.Count(n => !n.IsRead);
        }

        /// <summary>
        /// تعليم إشعار كمقروء
        /// </summary>
        public void MarkAsRead(int notificationId)
        {
            var notification = _context.Notifications.Find(notificationId);
            if (notification != null)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.Now;
                _context.SaveChanges();
            }
        }

        /// <summary>
        /// تعليم جميع الإشعارات كمقروءة
        /// </summary>
        public void MarkAllAsRead()
        {
            var unreadNotifications = _context.Notifications.Where(n => !n.IsRead).ToList();
            foreach (var notification in unreadNotifications)
            {
                notification.IsRead = true;
                notification.ReadAt = DateTime.Now;
            }
            _context.SaveChanges();
        }

        /// <summary>
        /// حذف إشعار
        /// </summary>
        public void DeleteNotification(int notificationId)
        {
            var notification = _context.Notifications.Find(notificationId);
            if (notification != null)
            {
                _context.Notifications.Remove(notification);
                _context.SaveChanges();
            }
        }

        /// <summary>
        /// حذف جميع الإشعارات المقروءة
        /// </summary>
        public void DeleteAllRead()
        {
            var readNotifications = _context.Notifications.Where(n => n.IsRead).ToList();
            _context.Notifications.RemoveRange(readNotifications);
            _context.SaveChanges();
        }

        /// <summary>
        /// فحص وإنشاء إشعارات تلقائياً
        /// هذه الدالة ستستدعى بشكل دوري من الخدمة الخلفية
        /// </summary>
        public void CheckAndGenerateNotifications()
        {
            // فحص انتهاء رصيد العملاء
            CheckClientBalances();

            // فحص المعاملات المتأخرة
            CheckDelayedTransactions();

            // فحص عجز الخزينة
            CheckTreasuryShortage();

            // فحص الفواتير غير المدفولة (المستحقات)
            CheckUnpaidPurchaseInvoices();

            // فحص انتهاء العقود
            CheckExpiringContracts();

            // فحص انتهاء عقود الموظفين
            CheckEmployeeContractExpiry();

            // فحص المشاريع المتوقفة
            CheckPausedProjects();

            // فحص خطوات الـ Workflow المتأخرة
            CheckDelayedWorkflowSteps();
        }

        private void CheckClientBalances()
        {
            // فحص رصيد العملاء أقل من حد معين
            var threshold = 1000m; // يمكن تعديله من الإعدادات
            var clientsWithLowBalance = _context.Clients
                .Where(c => c.Balance < threshold)
                .ToList();

            foreach (var client in clientsWithLowBalance)
            {
                // التحقق من عدم وجود إشعار مشابه مؤخر
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.BalanceExhausted &&
                                n.RelatedEntityId == client.ID &&
                                n.RelatedEntityType == "Client" &&
                                n.CreatedAt > DateTime.Now.AddDays(-1))
                    .FirstOrDefault();

                if (existingNotification == null)
                {
                    CreateNotification(
                        title: "انتهاء رصيد العميل",
                        message: $"رصيد العميل {client.OwnerName} وصل إلى {client.Balance:N2} ج.م",
                        type: NotificationType.BalanceExhausted,
                        priority: NotificationPriority.High,
                        relatedEntityId: client.ID,
                        relatedEntityType: "Client",
                        actionUrl: $"ClientDetails?id={client.ID}",
                        actionButtonText: "رؤية العميل"
                    );
                }
            }
        }

        private void CheckDelayedTransactions()
        {
            // فحص المعاملات المتأخرة لأكثر من 7 أيام
            var delayedThreshold = DateTime.Now.AddDays(-7);
            var delayedTransactions = _context.Transactions
                .Include(t => t.Client)
                .Include(t => t.Employee)
                .Where(t => t.Date < delayedThreshold)
                .ToList();

            foreach (var transaction in delayedTransactions)
            {
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.TransactionDelayed &&
                                n.RelatedEntityId == transaction.ID &&
                                n.RelatedEntityType == "Transaction" &&
                                n.CreatedAt > DateTime.Now.AddDays(-3))
                    .FirstOrDefault();

                if (existingNotification == null)
                {
                    var daysDelayed = (DateTime.Now - transaction.Date).Days;
                    var clientName = transaction.Client?.OwnerName ?? "غير محدد";
                    var typeDisplayName = GetEnumDisplayName(transaction.Type);
                    
                    CreateNotification(
                        title: "تأخر معاملة",
                        message: $"معاملة: {typeDisplayName} - العميل: {clientName} - المبلغ: {transaction.Amount:N2} ج.م - متأخرة منذ {daysDelayed} يوم",
                        type: NotificationType.TransactionDelayed,
                        priority: NotificationPriority.Medium,
                        relatedEntityId: transaction.ID,
                        relatedEntityType: "Transaction",
                        actionUrl: $"TransactionDetails?id={transaction.ID}",
                        actionButtonText: "رؤية المعاملة"
                    );
                }
            }
        }

        private string GetEnumDisplayName(Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            var attribute = field?.GetCustomAttribute<DisplayAttribute>();
            return attribute?.Name ?? value.ToString();
        }

        private void CheckTreasuryShortage()
        {
            // فحص عجز الخزينة
            var treasuryBalance = _context.TreasuryTransactions.Sum(t => t.Amount);
            var shortageThreshold = 5000m; // يمكن تعديله من الإعدادات

            if (treasuryBalance < shortageThreshold)
            {
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.TreasuryShortage &&
                                n.CreatedAt > DateTime.Now.AddDays(-1))
                    .FirstOrDefault();

                if (existingNotification == null)
                {
                    CreateNotification(
                        title: "عجز في الخزينة",
                        message: $"رصيد الخزينة الحالي {treasuryBalance:N2} ج.م أقل من الحد المسموح",
                        type: NotificationType.TreasuryShortage,
                        priority: NotificationPriority.Critical
                    );
                }
            }
        }

        private void CheckUnpaidPurchaseInvoices()
        {
            // فحص الموردين الذين لديهم رصيد مستحق (الباقي > 1000 جنيه)
            var supplierBalances = new Dictionary<int, decimal>();
            
            // حساب إجمالي الفواتير لكل مورد
            var invoiceTotals = _context.PurchaseInvoices
                .GroupBy(pi => pi.SupplierOrContractorId)
                .Select(g => new { SupplierId = g.Key, Total = g.Sum(pi => pi.TotalAmount) })
                .ToList();
            
            // حساب إجمالي المدفوعات لكل مورد
            var paymentTotals = _context.SupplierPayments
                .GroupBy(sp => sp.SupplierOrContractorId)
                .Select(g => new { SupplierId = g.Key, Total = g.Sum(sp => sp.Amount) })
                .ToList();
            
            // حساب الباقي لكل مورد
            var supplierIds = invoiceTotals.Select(x => x.SupplierId).Union(paymentTotals.Select(x => x.SupplierId)).ToList();
            foreach (var supplierId in supplierIds)
            {
                var invoicesTotal = invoiceTotals.FirstOrDefault(x => x.SupplierId == supplierId)?.Total ?? 0;
                var paymentsTotal = paymentTotals.FirstOrDefault(x => x.SupplierId == supplierId)?.Total ?? 0;
                var balance = invoicesTotal - paymentsTotal;
                supplierBalances[supplierId] = balance;
            }
            
            // فحص الموردين الذين لديهم رصيد > 1000 جنيه
            var threshold = 1000m;
            var suppliersWithBalance = supplierBalances
                .Where(kvp => kvp.Value > threshold)
                .ToList();
            
            foreach (var kvp in suppliersWithBalance)
            {
                var supplierId = kvp.Key;
                var balance = kvp.Value;
                
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.SupplierOverdue &&
                                n.RelatedEntityId == supplierId &&
                                n.RelatedEntityType == "SupplierBalance" &&
                                n.CreatedAt > DateTime.Now.AddDays(-7))
                    .FirstOrDefault();
                
                if (existingNotification == null)
                {
                    var supplier = _context.SuppliersOrContractors.Find(supplierId);
                    var supplierName = supplier?.Name ?? "مورد غير معروف";
                    
                    CreateNotification(
                        title: "رصيد مستحق للمورد",
                        message: $"المورد {supplierName} لديه رصيد مستحق قدره {balance:N2} ج.م - يرجى الدفع",
                        type: NotificationType.SupplierOverdue,
                        priority: balance > 10000 ? NotificationPriority.High : NotificationPriority.Medium,
                        relatedEntityId: supplierId,
                        relatedEntityType: "SupplierBalance",
                        actionUrl: null,
                        actionButtonText: null
                    );
                }
            }
        }

        private void CheckExpiringContracts()
        {
            // فحص العقود المنتهية خلال 30 يوم
            var expiryThreshold = DateTime.Now.AddDays(30);
            var expiringContracts = _context.NewContracts
                .Where(c => c.EndDate.HasValue && c.EndDate <= expiryThreshold && c.EndDate > DateTime.Now)
                .ToList();

            foreach (var contract in expiringContracts)
            {
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.ContractExpiring &&
                                n.RelatedEntityId == contract.ID &&
                                n.RelatedEntityType == "Contract" &&
                                n.CreatedAt > DateTime.Now.AddDays(-7))
                    .FirstOrDefault();

                if (existingNotification == null)
                {
                    var daysRemaining = (contract.EndDate.Value - DateTime.Now).Days;
                    CreateNotification(
                        title: "انتهاء عقد",
                        message: $"عقد {contract.Client?.OwnerName ?? "العميل"} سينتهي خلال {daysRemaining} يوم",
                        type: NotificationType.ContractExpiring,
                        priority: daysRemaining <= 7 ? NotificationPriority.High : NotificationPriority.Medium,
                        relatedEntityId: contract.ID,
                        relatedEntityType: "Contract",
                        actionUrl: $"ContractDetails?id={contract.ID}",
                        actionButtonText: "رؤية العقد"
                    );
                }
            }
        }

        private void CheckEmployeeContractExpiry()
        {
            // فحص عقود الموظفين المنتهية خلال 30 يوم
            var expiryThreshold = DateTime.Now.AddDays(30);
            var employees = _context.Employees.ToList();

            foreach (var employee in employees)
            {
                if (employee.ContractEndDate.HasValue &&
                    employee.ContractEndDate <= expiryThreshold &&
                    employee.ContractEndDate > DateTime.Now)
                {
                    var existingNotification = _context.Notifications
                        .Where(n => n.Type == NotificationType.EmployeeContractExpiring &&
                                    n.RelatedEntityId == employee.Id &&
                                    n.RelatedEntityType == "Employee" &&
                                    n.CreatedAt > DateTime.Now.AddDays(-7))
                        .FirstOrDefault();

                    if (existingNotification == null)
                    {
                        var daysRemaining = (employee.ContractEndDate.Value - DateTime.Now).Days;
                        CreateNotification(
                            title: "انتهاء عقد موظف",
                            message: $"عقد الموظف {employee.Name} سينتهي خلال {daysRemaining} يوم",
                            type: NotificationType.EmployeeContractExpiring,
                            priority: daysRemaining <= 7 ? NotificationPriority.High : NotificationPriority.Medium,
                            relatedEntityId: employee.Id,
                            relatedEntityType: "Employee",
                            actionUrl: $"EmployeeDetails?id={employee.Id}",
                            actionButtonText: "رؤية الموظف"
                        );
                    }
                }
            }
        }

        private void CheckPausedProjects()
        {
            // فحص المشاريع المتوقفة
            var pausedProjects = _context.SiteProjects
                .Where(p => p.Status == "متوقفة")
                .ToList();

            foreach (var project in pausedProjects)
            {
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.ProjectPaused &&
                                n.RelatedEntityId == project.Id &&
                                n.RelatedEntityType == "SiteProject" &&
                                n.CreatedAt > DateTime.Now.AddDays(-7))
                    .FirstOrDefault();

                if (existingNotification == null)
                {
                    CreateNotification(
                        title: "توقف مشروع",
                        message: $"المشروع {project.ProjectName} متوقف حالياً",
                        type: NotificationType.ProjectPaused,
                        priority: NotificationPriority.High,
                        relatedEntityId: project.Id,
                        relatedEntityType: "SiteProject",
                        actionUrl: $"ProjectDetails?id={project.Id}",
                        actionButtonText: "رؤية المشروع"
                    );
                }
            }
        }

        private void CheckDelayedWorkflowSteps()
        {
            // فحص خطوات الـ Workflow المتأخرة (أكثر من أسبوع)
            var delayedThreshold = DateTime.Now.AddDays(-7);
            var delayedSteps = _context.WorkflowSteps
                .Where(ws => ws.StartDate.HasValue &&
                           ws.StartDate < delayedThreshold &&
                           ws.Status != "مكتملة")
                .ToList();

            foreach (var step in delayedSteps)
            {
                var existingNotification = _context.Notifications
                    .Where(n => n.Type == NotificationType.WorkflowStepDelayed &&
                                n.RelatedEntityId == step.Id &&
                                n.RelatedEntityType == "WorkflowStep" &&
                                n.CreatedAt > DateTime.Now.AddDays(-3))
                    .FirstOrDefault();

                if (existingNotification == null)
                {
                    CreateNotification(
                        title: "تأخر بند",
                        message: $"البند {step.Name} متأخر منذ {(DateTime.Now - step.StartDate.Value).Days} يوم",
                        type: NotificationType.WorkflowStepDelayed,
                        priority: NotificationPriority.Medium,
                        relatedEntityId: step.Id,
                        relatedEntityType: "WorkflowStep",
                        actionUrl: $"WorkflowStepDetails?id={step.Id}",
                        actionButtonText: "رؤية البند"
                    );
                }
            }
        }

        /// <summary>
        /// حذف جميع الإشعارات التلقائية (غير المخصصة)
        /// </summary>
        public void DeleteAllAutoNotifications()
        {
            var autoNotifications = _context.Notifications
                .Where(n => n.Type != NotificationType.General)
                .ToList();
            
            _context.Notifications.RemoveRange(autoNotifications);
            _context.SaveChanges();
        }

        /// <summary>
        /// فحص التذكيرات المجدولة وإرسالها
        /// </summary>
        public List<Notification> CheckScheduledReminders()
        {
            try
            {
                var now = DateTime.Now;
                
                // Find notifications that have a reminder date in the past or now, and haven't been sent yet
                var pendingReminders = _context.Notifications
                    .Where(n => n.ReminderDate.HasValue &&
                               n.ReminderDate <= now &&
                               !n.IsReminderSent)
                    .ToList();

                var remindersToSend = new List<Notification>();
                
                foreach (var reminder in pendingReminders)
                {
                    // Mark as sent
                    reminder.IsReminderSent = true;
                    reminder.IsRead = false; // Make it unread so it appears in the notification list
                    reminder.Priority = NotificationPriority.High; // Make it high priority
                    remindersToSend.Add(reminder);
                    
                    System.Diagnostics.Debug.WriteLine($"Reminder scheduled to send: {reminder.Title} at {reminder.ReminderDate}");
                }

                if (remindersToSend.Count > 0)
                {
                    _context.SaveChanges();
                    System.Diagnostics.Debug.WriteLine($"Total reminders to send: {remindersToSend.Count}");
                }

                return remindersToSend;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in CheckScheduledReminders: {ex.Message}");
                return new List<Notification>();
            }
        }
    }
}
