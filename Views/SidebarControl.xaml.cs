using System.Windows;
using System.Windows.Controls;
using System.Linq;
using SimpleAccountingAppNew;
using SimpleAccountingAppNew.Models;
using SimpleAccountingAppNew.Views.Workflow;

namespace SimpleAccountingAppNew.Views
{
    public partial class SidebarControl : UserControl
    {
        private bool isExpanded = true;

        public SidebarControl()
        {
            InitializeComponent();
        }

        private void ToggleSidebarButton_Click(object sender, RoutedEventArgs e)
        {
            if (isExpanded)
            {
                SidebarBorder.Width = 60;
                isExpanded = false;
            }
            else
            {
                SidebarBorder.Width = 220;
                isExpanded = true;
            }
        }

        private void Home_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            window?.Hide();
            var homePage = new HomePage();
            homePage.Show();
            window?.Close();
        }

        private void Clients_Click(object sender, RoutedEventArgs e)
        {
            var accountsForm = new AccountsForm();
            accountsForm.Show();
            CloseCurrentWindow();
        }

        private void ClientBalances_Click(object sender, RoutedEventArgs e)
        {
            var clientsSummaryPage = new ClientsSummaryPage();
            clientsSummaryPage.Show();
            CloseCurrentWindow();
        }

        private void Contracts_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            window?.Hide();
            var contractsWindow = new ProfessionalContractsWindow();
            contractsWindow.Show();
            window?.Close();
        }

        private void Workflow_Click(object sender, RoutedEventArgs e)
        {
            var workflowDashboard = new WorkflowDashboard();
            workflowDashboard.Show();
            CloseCurrentWindow();
        }

        private void Suppliers_Click(object sender, RoutedEventArgs e)
        {
            var suppliersPage = new SuppliersPage();
            suppliersPage.Show();
            CloseCurrentWindow();
        }

        private void PurchaseInvoices_Click(object sender, RoutedEventArgs e)
        {
            var purchaseInvoicesPage = new PurchaseInvoicesPage();
            purchaseInvoicesPage.Show();
            CloseCurrentWindow();
        }

        private void SupplierPayments_Click(object sender, RoutedEventArgs e)
        {
            var supplierPaymentsPage = new SupplierPaymentsPage();
            supplierPaymentsPage.Show();
            CloseCurrentWindow();
        }

        private void SupplierStatement_Click(object sender, RoutedEventArgs e)
        {
            var supplierStatementPage = new SupplierAccountStatementPage();
            supplierStatementPage.Show();
            CloseCurrentWindow();
        }

        private void Treasury_Click(object sender, RoutedEventArgs e)
        {
            var treasuryWindow = new TreasuryWindow();
            treasuryWindow.Owner = Window.GetWindow(this);
            treasuryWindow.Show();
            CloseCurrentWindow();
        }

        private void OfficeExpenses_Click(object sender, RoutedEventArgs e)
        {
            var officeAccountsForm = new OfficeAccountsForm();
            officeAccountsForm.Owner = Window.GetWindow(this);
            officeAccountsForm.Show();
            CloseCurrentWindow();
        }

        private void Employees_Click(object sender, RoutedEventArgs e)
        {
            var employeesPage = new EmployeesPage();
            employeesPage.Owner = Window.GetWindow(this);
            employeesPage.Show();
            CloseCurrentWindow();
        }

        private void Reports_Click(object sender, RoutedEventArgs e)
        {
            var reportsWindow = new AdvancedReportsWindow();
            reportsWindow.Owner = Window.GetWindow(this);
            reportsWindow.Show();
            CloseCurrentWindow();
        }

        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            var backupWindow = new BackupRestoreWindow();
            backupWindow.Owner = Window.GetWindow(this);
            backupWindow.Show();
            CloseCurrentWindow();
        }

        private void Users_Click(object sender, RoutedEventArgs e)
        {
            var userManagementPage = new UserManagementPage();
            userManagementPage.Show();
            CloseCurrentWindow();
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("هل أنت متأكد أنك تريد تسجيل الخروج؟", "تأكيد تسجيل الخروج", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                App.ShutdownApplication();
            }
        }

        private void CloseCurrentWindow()
        {
            var window = Window.GetWindow(this);
            window?.Close();
        }
    }
}