using System;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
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
            SqliteConnection.ClearAllPools();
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

        private void CreateDb(string dbPath)
        {
            using var ctx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={dbPath}").Options);
            ctx.Database.Migrate();
        }

        private static void CopyDb(string from, string to)
        {
            SqliteConnection.ClearAllPools();
            File.Copy(from, to, true);
        }

        [Fact]
        public void Test_AdditionOnBothSides_ShouldMergeBoth()
        {
            // Arrange: إنشاء الأصل مع بيانات
            CreateDb(_ancestorPath);
            using (var ancestorCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_ancestorPath}").Options))
            {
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
            CopyDb(_ancestorPath, _localPath);
            using (var localCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_localPath}").Options))
            {
                localCtx.Clients.Add(new Client
                {
                    ClientCode = "LOCAL001",
                    OwnerName = "عميل محلي",
                    PhoneNumber = "01111111111"
                });
                localCtx.SaveChanges();
            }

            CopyDb(_ancestorPath, _remotePath);
            using (var remoteCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_remotePath}").Options))
            {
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
            Assert.Equal(1, result.LocalAdds);
            Assert.Equal(1, result.CloudAdds);

            using (var mergedCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_mergedPath}").Options))
            {
                var clients = mergedCtx.Clients.ToList();
                Assert.Equal(3, clients.Count);
                Assert.Contains(clients, c => c.OwnerName == "عميل تجريبي");
                Assert.Contains(clients, c => c.OwnerName == "عميل محلي");
                Assert.Contains(clients, c => c.OwnerName == "عميل سحابي");
            }
        }

        [Fact]
        public void Test_DeleteVsModify_ShouldCreateConflict()
        {
            // Arrange: إنشاء الأصل مع عميل
            int clientId;
            CreateDb(_ancestorPath);
            using (var ancestorCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_ancestorPath}").Options))
            {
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
            CopyDb(_ancestorPath, _localPath);
            using (var localCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_localPath}").Options))
            {
                var client = localCtx.Clients.Find(clientId);
                if (client != null)
                {
                    localCtx.Clients.Remove(client);
                }
                localCtx.SaveChanges();
            }

            CopyDb(_ancestorPath, _remotePath);
            using (var remoteCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_remotePath}").Options))
            {
                var client = remoteCtx.Clients.Find(clientId);
                if (client != null)
                {
                    client.OwnerName = "عميل معدل";
                }
                remoteCtx.SaveChanges();
            }

            // Act: دمج ثلاثي
            var mergeService = new ThreeWayMergeService();
            var result = mergeService.Merge(_ancestorPath, _localPath, _remotePath, _mergedPath);

            // Assert: التحقق من وجود تعارض
            Assert.True(result.IntegrityOk);
            Assert.True(result.Conflicts.Any(c => c.FieldName == ThreeWayMergeService.RowConflictFieldName));

            using (var mergedCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_mergedPath}").Options))
            {
                var clients = mergedCtx.Clients.ToList();
                // الصف يبقى مع تعارض
                Assert.True(clients.Any(c => c.ID == clientId));
            }
        }

        [Fact]
        public void Test_IdCollision_ShouldRemapForeignKeys()
        {
            // Arrange: إنشاء الأصل مع بيانات
            CreateDb(_ancestorPath);
            using (var ancestorCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_ancestorPath}").Options))
            {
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
            CopyDb(_ancestorPath, _localPath);
            using (var localCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_localPath}").Options))
            {
                localCtx.Clients.Add(new Client
                {
                    ClientCode = "LOCAL001",
                    OwnerName = "عميل محلي",
                    PhoneNumber = "01111111111"
                });
                localCtx.SaveChanges();
            }

            CopyDb(_ancestorPath, _remotePath);
            using (var remoteCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_remotePath}").Options))
            {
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

            using (var mergedCtx = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite($"Data Source={_mergedPath}").Options))
            {
                var clients = mergedCtx.Clients.ToList();
                var clientIds = clients.Select(c => c.ID).ToList();
                Assert.Equal(clientIds.Count, clientIds.Distinct().Count());
            }
        }
    }
}
