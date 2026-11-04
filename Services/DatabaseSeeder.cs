using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Models;

namespace SimpleAccountingAppNew.Services
{
    public static class DatabaseSeeder
    {
        public static void SeedDefaultUsers(AppDbContext context)
        {
            try
            {
                // التحقق من وجود مستخدمين
                if (!context.Users.Any())
                {
                    // creating default admin user
                    var defaultAdmin = new User
                    {
                        Username = "admin",
                        PasswordHash = PasswordHasher.HashPassword("123"),
                        Role = UserRole.Admin
                    };

                    context.Users.Add(defaultAdmin);

                    // إنشاء مستخدم محاسب
                    var accountantUser = new User
                    {
                        Username = "accountant",
                        PasswordHash = PasswordHasher.HashPassword("123"),
                        Role = UserRole.Accountant
                    };

                    context.Users.Add(accountantUser);

                    // إنشاء مستخدم مشاهد
                    var viewerUser = new User
                    {
                        Username = "viewer",
                        PasswordHash = PasswordHasher.HashPassword("123"),
                        Role = UserRole.Viewer
                    };

                    context.Users.Add(viewerUser);

                    context.SaveChanges();

                    Console.WriteLine("تم إنشاء المستخدمين الافتراضيين بنجاح");
                }

                // Seed clients
                if (!context.Clients.Any())
                {
                    var clients = new[]
                    {
                        new Client 
                        { 
                            OwnerName = "Ahmed Mohamed", 
                            IDCardNumber = "12345678901234", 
                            Address = "123 Street, Cairo", 
                            CityAndGovernorate = "Cairo",
                            PhoneNumber = "01234567890"
                        },
                        new Client 
                        { 
                            OwnerName = "Sara Ali", 
                            IDCardNumber = "98765432109876", 
                            Address = "456 Avenue, Giza", 
                            CityAndGovernorate = "Giza",
                            PhoneNumber = "01123456789"
                        }
                    };
                    context.Clients.AddRange(clients);
                    Console.WriteLine("Default clients created successfully");
                }

                // Seed engineers
                if (!context.Engineers.Any())
                {
                    var engineers = new[]
                    {
                        new Engineer 
                        { 
                            Name = "Engineer Karim Hassan", 
                            EngineeringRegistry = "12345", 
                            PhoneNumber = "01098765432",
                            Address = "123 Engineering Street, Cairo"
                        },
                        new Engineer 
                        { 
                            Name = "Engineer Mona Ibrahim", 
                            EngineeringRegistry = "67890", 
                            PhoneNumber = "01234567891",
                            Address = "456 Architecture Avenue, Giza"
                        }
                    };
                    context.Engineers.AddRange(engineers);
                    Console.WriteLine("Default engineers created successfully");
                }

                context.SaveChanges();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"خطأ في إنشاء البيانات الافتراضية: {ex.Message}");
            }
        }
    }
}
