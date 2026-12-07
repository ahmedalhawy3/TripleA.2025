using System;
using System.IO;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using SimpleAccountingAppNew.Services;
using Xunit;

namespace SimpleAccountingAppNew.Tests
{
    public class ThreeWayMergeTests : IDisposable
    {
        private readonly string _testDir;
        private readonly string _ancestorPath;
        private readonly string _localPath;
        private readonly string _remotePath;
        private readonly string _mergedPath;

        public ThreeWayMergeTests()
        {
            _testDir = Path.Combine(Path.GetTempPath(), "TripleA_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_testDir);

            _ancestorPath = Path.Combine(_testDir, "ancestor.db");
            _localPath = Path.Combine(_testDir, "local.db");
            _remotePath = Path.Combine(_testDir, "remote.db");
            _mergedPath = Path.Combine(_testDir, "merged.db");
        }

        public void Dispose()
        {
            if (Directory.Exists(_testDir))
            {
                try
                {
                    Directory.Delete(_testDir, true);
                }
                catch
                {
                    // تجاهل خطأ الحذف
                }
            }
        }

        private AppDbContext CreateDbContext(string dbPath)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}")
                .Options;

            var context = new AppDbContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        [Fact]
        public void Test_AdditionOnBothSides_ShouldMergeBoth()
        {
            // Arrange: إنشاء الأصل مع بيانات
            using (var ancestorCtx = CreateDbContext(_ancestorPath))
            {
                ancestorCtx.Database.Migrate();
                var client = new Client
                {
                    ClientCode = "TEST001",
                    OwnerName = "عميل تجريبي",
                    PhoneNumber = "01000000000"
                };
                ancestorCtx.Clients.Add(client);
                ancestorCtx.SaveChanges();
            }

            // Act: إضافة بيانات مختلفة على الجانبين
            using (var localCtx = CreateDbContext(_localPath))
            {
                localCtx.Database.Migrate();
                File.Copy(_ancestorPath, _localPath, true);
                localCtx.Clients.Add(new Client
                {
                    ClientCode = "LOCAL001",
                    OwnerName = "عميل محلي",
                    PhoneNumber = "01111111111"
                });
                localCtx.SaveChanges();
            }

            using (var remoteCtx = CreateDbContext(_remotePath))
            {
                remoteCtx.Database.Migrate();
                File.Copy(_ancestorPath, _remotePath, true);
                remoteCtx.Clients.Add(new Client
                {
                    ClientCode = "CLOUD001",
                    OwnerName = "عميل سحابي",
                    PhoneNumber = "02222222222"
                });
                remoteCtx.SaveChanges();
            }

            // Act: دمج ثلاثي
            var mergeService = new ThreeWayMergeService();
            var result = mergeService.Merge(_ancestorPath, _localPath, _remotePath, _mergedPath);

            // Assert: التحقق من نجاح الدمج
            Assert.True(result.IntegrityOk);
            Assert.Equal(2, result.LocalAdds);
            Assert.Equal(1, result.CloudAdds);

            using (var mergedCtx = CreateDbContext(_mergedPath))
            {
                var clients = mergedCtx.Clients.ToList();
                Assert.Equal(3, clients.Count);
                Assert.Contains(clients, c => c.OwnerName == "عميل تجريبي");
                Assert.Contains(clients, c => c.OwnerName == "عميل محلي");
                Assert.Contains(clients, c => c.OwnerName == "عميل سحابي");
            }
        }

        [Fact]
        public void Test_DeleteVsModify_ShouldPrioritizeDelete()
        {
            // Arrange: إنشاء الأصل مع عميل
            int clientId;
            using (var ancestorCtx = CreateDbContext(_ancestorPath))
            {
                ancestorCtx.Database.Migrate();
                var client = new Client
                {
                    ClientCode = "DELETE001",
                    OwnerName = "عميل للحذف",
                    PhoneNumber = "01000000000"
                };
                ancestorCtx.Clients.Add(client);
                ancestorCtx.SaveChanges();
                clientId = client.ID;
            }

            // Act: حذف على الجانب المحلي وتعديل على الجانب السحابي
            using (var localCtx = CreateDbContext(_localPath))
            {
                localCtx.Database.Migrate();
                File.Copy(_ancestorPath, _localPath, true);
                var client = localCtx.Clients.Find(clientId);
                if (client != null)
                {
                    localCtx.Clients.Remove(client);
                }
                localCtx.SaveChanges();
            }

            using (var remoteCtx = CreateDbContext(_remotePath))
            {
                remoteCtx.Database.Migrate();
                File.Copy(_ancestorPath, _remotePath, true);
                var client = remoteCtx.Clients.Find(clientId);
                client.OwnerName = "عميل معدل";
                remoteCtx.SaveChanges();
            }

            // Act: دمج ثلاثي
            var mergeService = new ThreeWayMergeService();
            var result = mergeService.Merge(_ancestorPath, _localPath, _remotePath, _mergedPath);

            // Assert: التحقق من الحذف
            Assert.True(result.IntegrityOk);

            using (var mergedCtx = CreateDbContext(_mergedPath))
            {
                var clients = mergedCtx.Clients.ToList();
                Assert.False(clients.Any(c => c.ID == clientId));
            }
        }

        [Fact]
        public void Test_IdCollision_ShouldRemapForeignKeys()
        {
            // Arrange: إنشاء الأصل مع بيانات
            using (var ancestorCtx = CreateDbContext(_ancestorPath))
            {
                ancestorCtx.Database.Migrate();
                var client = new Client
                {
                    ClientCode = "COLLISION001",
                    OwnerName = "عميل تجريبي",
                    PhoneNumber = "01000000000"
                };
                ancestorCtx.Clients.Add(client);
                ancestorCtx.SaveChanges();
            }

            // Act: إضافة بيانات على الجانبين
            using (var localCtx = CreateDbContext(_localPath))
            {
                localCtx.Database.Migrate();
                File.Copy(_ancestorPath, _localPath, true);
                localCtx.Clients.Add(new Client
                {
                    ClientCode = "LOCAL001",
                    OwnerName = "عميل محلي",
                    PhoneNumber = "01111111111"
                });
                localCtx.SaveChanges();
            }

            using (var remoteCtx = CreateDbContext(_remotePath))
            {
                remoteCtx.Database.Migrate();
                File.Copy(_ancestorPath, _remotePath, true);
                remoteCtx.Clients.Add(new Client
                {
                    ClientCode = "CLOUD001",
                    OwnerName = "عميل سحابي",
                    PhoneNumber = "02222222222"
                });
                remoteCtx.SaveChanges();
            }

            // Act: دمج ثلاثي
            var mergeService = new ThreeWayMergeService();
            var result = mergeService.Merge(_ancestorPath, _localPath, _remotePath, _mergedPath);

            // Assert: التحقق من عدم وجود تكرار معرفات
            Assert.True(result.IntegrityOk);

            using (var mergedCtx = CreateDbContext(_mergedPath))
            {
                var clients = mergedCtx.Clients.ToList();
                var clientIds = clients.Select(c => c.ID).ToList();
                Assert.Equal(clientIds.Count, clientIds.Distinct().Count());
            }
        }

        [Fact]
        public void Test_ChangeAfterSnapshot_ShouldDetect()
        {
            // Arrange: إنشاء الأصل
            using (var ancestorCtx = CreateDbContext(_ancestorPath))
            {
                ancestorCtx.Database.Migrate();
                var client = new Client
                {
                    ClientCode = "SNAPSHOT001",
                    OwnerName = "عميل تجريبي",
                    PhoneNumber = "01000000000"
                };
                ancestorCtx.Clients.Add(client);
                ancestorCtx.SaveChanges();
            }

            // Act: إنشاء نسخة محلية من الأصل ثم تعديلها
            File.Copy(_ancestorPath, _localPath, true);

            using (var localCtx = CreateDbContext(_localPath))
            {
                var client = localCtx.Clients.First();
                client.OwnerName = "عميل معدل بعد اللقطة";
                localCtx.SaveChanges();
            }

            // Act: حساب بصمة قاعدة البيانات (بسيط - باستخدام حجم الملف)
            var snapshotHash = new FileInfo(_ancestorPath).Length;
            var currentHash = new FileInfo(_localPath).Length;

            // Assert: التحقق من اكتشاف التغيير
            Assert.NotEqual(snapshotHash, currentHash);
        }
    }
}
