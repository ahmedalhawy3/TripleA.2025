using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;

namespace SimpleAccountingAppNew.Services
{
    public class AutoCADImportService
    {
        public class QuantityItem
        {
            public string Layer { get; set; }
            public string BlockName { get; set; }
            public string Handle { get; set; }
            public double X { get; set; }
            public double Y { get; set; }
            public double Z { get; set; }
            public string Description { get; set; }
            public int Count { get; set; }
            public Dictionary<string, string> Attributes { get; set; } = new Dictionary<string, string>();
        }

        public class TableData
        {
            public string TableName { get; set; }
            public List<TableCell> Cells { get; set; } = new List<TableCell>();
        }

        public class TableCell
        {
            public int Row { get; set; }
            public int Column { get; set; }
            public string Text { get; set; }
        }

        public List<QuantityItem> ImportQuantitiesFromDWG(string dwgFilePath)
        {
            var quantities = new List<QuantityItem>();

            try
            {
                // ديناميكي COM Interop لـ AutoCAD
                var acadType = Type.GetTypeFromProgID("AutoCAD.Application");
                if (acadType == null)
                {
                    throw new Exception("AutoCAD غير مثبت على الجهاز");
                }

                dynamic acad = Activator.CreateInstance(acadType);
                acad.Visible = false;

                try
                {
                    // فتح المستند مع إعادة المحاولة
                    dynamic activeDoc = null;
                    int maxRetries = 3;
                    for (int i = 0; i < maxRetries; i++)
                    {
                        try
                        {
                            activeDoc = acad.Documents.Open(dwgFilePath);
                            break;
                        }
                        catch (COMException ex) when (ex.ErrorCode == unchecked((int)0x80010001))
                        {
                            if (i == maxRetries - 1)
                                throw;
                            System.Threading.Thread.Sleep(2000); // انتظار 2 ثانية
                        }
                    }

                    // تأخير إضافي للتأكد من أن المستند جاهز
                    System.Threading.Thread.Sleep(3000);

                    dynamic modelSpace = activeDoc.ModelSpace;

                    foreach (dynamic entity in modelSpace)
                    {
                        try
                        {
                            var item = new QuantityItem
                            {
                                Layer = entity.Layer ?? "",
                                Handle = entity.Handle ?? ""
                            };

                            // استخراج Blocks
                            if (entity.ObjectName != null && entity.ObjectName.ToString().Contains("BlockReference"))
                            {
                                item.BlockName = entity.Name ?? "";
                                item.Count = 1;

                                // استخراج Position
                                try
                                {
                                    dynamic insertionPoint = entity.InsertionPoint;
                                    item.X = insertionPoint[0];
                                    item.Y = insertionPoint[1];
                                    item.Z = insertionPoint.Length > 2 ? insertionPoint[2] : 0;
                                }
                                catch { }

                                // استخراج Attributes
                                try
                                {
                                    var attributes = entity.GetAttributes();
                                    foreach (dynamic attr in attributes)
                                    {
                                        if (attr.TagString != null && attr.TextString != null)
                                        {
                                            item.Attributes[attr.TagString.ToString()] = attr.TextString.ToString();
                                        }
                                    }
                                }
                                catch { }

                                quantities.Add(item);
                            }
                            // استخراج Lines والـ Polylines (لحساب الطول)
                            else if (entity.ObjectName != null && 
                                    (entity.ObjectName.ToString().Contains("Line") || 
                                     entity.ObjectName.ToString().Contains("Polyline")))
                            {
                                item.Description = entity.ObjectName.ToString();
                                item.Count = 1;

                                try
                                {
                                    if (entity.ObjectName.ToString().Contains("Line"))
                                    {
                                        dynamic startPoint = entity.StartPoint;
                                        dynamic endPoint = entity.EndPoint;
                                        double dx = endPoint[0] - startPoint[0];
                                        double dy = endPoint[1] - startPoint[1];
                                        double dz = endPoint.Length > 2 ? endPoint[2] - startPoint[2] : 0;
                                        item.Description += $" - الطول: {Math.Sqrt(dx*dx + dy*dy + dz*dz):F2}";
                                    }
                                }
                                catch { }

                                quantities.Add(item);
                            }
                        }
                        catch (Exception ex)
                        {
                            // تجاهل العناصر التي لا يمكن قراءتها
                            continue;
                        }
                    }

                    // استخراج الجداول (Tables)
                    try
                    {
                        dynamic tables = activeDoc.Tables;
                        if (tables != null)
                        {
                            foreach (dynamic table in tables)
                            {
                                // يمكن إضافة منطق استخراج الجداول هنا
                            }
                        }
                    }
                    catch { }

                    activeDoc.Close(false);
                }
                finally
                {
                    acad.Quit();
                }
            }
            catch (COMException ex)
            {
                throw new Exception($"خطأ في الاتصال بـ AutoCAD: {ex.Message}");
            }
            catch (Exception ex)
            {
                throw new Exception($"خطأ في استيراد DWG: {ex.Message}");
            }

            return quantities;
        }

        public List<TableData> ImportTablesFromDWG(string dwgFilePath)
        {
            var tables = new List<TableData>();

            try
            {
                var acadType = Type.GetTypeFromProgID("AutoCAD.Application");
                if (acadType == null)
                {
                    throw new Exception("AutoCAD غير مثبت على الجهاز");
                }

                dynamic acad = Activator.CreateInstance(acadType);
                acad.Visible = false;

                try
                {
                    // فتح المستند مع إعادة المحاولة
                    dynamic activeDoc = null;
                    int maxRetries = 3;
                    for (int i = 0; i < maxRetries; i++)
                    {
                        try
                        {
                            activeDoc = acad.Documents.Open(dwgFilePath);
                            break;
                        }
                        catch (COMException ex) when (ex.ErrorCode == unchecked((int)0x80010001))
                        {
                            if (i == maxRetries - 1)
                                throw;
                            System.Threading.Thread.Sleep(2000);
                        }
                    }

                    System.Threading.Thread.Sleep(3000);

                    dynamic tableCollection = activeDoc.Tables;

                    if (tableCollection != null)
                    {
                        foreach (dynamic table in tableCollection)
                        {
                            try
                            {
                                var tableData = new TableData
                                {
                                    TableName = table.Name ?? "Table"
                                };

                                // استخراج خلايا الجدول
                                for (int row = 0; row < table.Rows; row++)
                                {
                                    for (int col = 0; col < table.Columns; col++)
                                    {
                                        try
                                        {
                                            dynamic cell = table.Cell(row, col);
                                            tableData.Cells.Add(new TableCell
                                            {
                                                Row = row,
                                                Column = col,
                                                Text = cell.TextString ?? ""
                                            });
                                        }
                                        catch { }
                                    }
                                }

                                tables.Add(tableData);
                            }
                            catch { }
                        }
                    }

                    activeDoc.Close(false);
                }
                finally
                {
                    acad.Quit();
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"خطأ في استيراد الجداول: {ex.Message}");
            }

            return tables;
        }

        public bool IsAutoCADInstalled()
        {
            try
            {
                var acadType = Type.GetTypeFromProgID("AutoCAD.Application");
                return acadType != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
