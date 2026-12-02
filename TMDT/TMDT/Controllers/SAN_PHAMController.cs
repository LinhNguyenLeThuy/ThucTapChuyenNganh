using OfficeOpenXml;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TMDT.Attribute;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class SAN_PHAMController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: SAN_PHAM
        public ActionResult Index(string searchString, int? page)
        {
            var sanPham = db.SAN_PHAM.AsQueryable();

            if (!String.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                sanPham = sanPham.Where(s => s.Ten_San_Pham.Contains(searchString));
            }
            ViewBag.CurrentSearch = searchString;
            sanPham = sanPham.OrderBy(d => d.Ma_San_Pham);
            int pageSize = 5;                  // Số lượng dòng hiển thị trên mỗi trang
            int pageNumber = (page ?? 1);
            return View(sanPham.ToPagedList(pageNumber, pageSize));
        }

        // GET: SAN_PHAM/Details/5
        [HasPermission("XEM_CHI_TIET_SAN_PHAM")]
        public ActionResult Details(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            SAN_PHAM sAN_PHAM = db.SAN_PHAM
                                  .Include(s => s.DANH_MUC)
                                  .Include(s => s.HANG_SAN_XUAT)
                                  .Include(s => s.HINH_ANH)
                                  .Include(s => s.BIEN_THE_SP)
                                  .FirstOrDefault(s => s.Ma_San_Pham == id);
            if (sAN_PHAM == null)
            {
                return HttpNotFound();
            }
            return View(sAN_PHAM);
        }

        // GET: SAN_PHAM/Create
        [HttpGet]
        [HasPermission("THEM_SP")]
        public ActionResult Create()
        {
            string lastMaSP = db.SAN_PHAM
                                .OrderByDescending(x => x.Ma_San_Pham)
                                .Select(x => x.Ma_San_Pham)
                                .FirstOrDefault();

            string nextMaSP = AutoGenerateKey.CreateNextCode(lastMaSP, "SP", 7);

            SAN_PHAM sanPhamMoi = new SAN_PHAM();
            sanPhamMoi.Ma_San_Pham = nextMaSP;

            PopulateDropdowns();

            return View(sanPhamMoi);
        }

        // POST: SAN_PHAM/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Ma_San_Pham,Ten_San_Pham,Mo_Ta,Ma_Hang_SX,Ma_Danh_Muc")] SAN_PHAM sAN_PHAM, string[] sku, string[] maMau, string[] maDungLuong, decimal[] giaGoc, int[] slKho, HttpPostedFileBase[] anhSanPham,
        HttpPostedFileBase fileImportSpecs)
        {
            if (sku != null && sku.Length > 0)
            {
                // 1.1. Chuẩn hóa chuỗi SKU (bỏ khoảng trắng đầu cuối)
                var cleanedSkus = sku.Select(s => s?.Trim()).ToArray();
                // 1.2. Kiểm tra SKU rỗng/chưa nhập
                for (int i = 0; i < cleanedSkus.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(cleanedSkus[i]))
                    {
                        ModelState.AddModelError("", $"Dòng biến thể thứ {i + 1} chưa nhập mã SKU!");
                    }
                }

                // 1.3. Kiểm tra trùng lặp SKU ngay trong danh sách gửi lên (Duplicate in Form)
                var duplicateSkusInForm = cleanedSkus
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();

                if (duplicateSkusInForm.Any())
                {
                    ModelState.AddModelError("", $"Mã SKU bị trùng lặp giữa các biến thể đang thêm: {string.Join(", ", duplicateSkusInForm)}");
                }

                // 1.4. Kiểm tra trùng lặp SKU với dữ liệu đã có trong Database 
                var nonNullSkus = cleanedSkus.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
                var existingSkisInDb = db.BIEN_THE_SP
                    .Where(b => nonNullSkus.Contains(b.SKU))
                    .Select(b => b.SKU)
                    .ToList();

                if (existingSkisInDb.Any())
                {
                    ModelState.AddModelError("", $"Mã SKU đã tồn tại trên hệ thống: {string.Join(", ", existingSkisInDb)}");
                }
            }
            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        db.SAN_PHAM.Add(sAN_PHAM);
                        db.SaveChanges();

                        if (anhSanPham != null && anhSanPham.Length > 0)
                        {
                            int sttAnh = 1;
                            foreach (var file in anhSanPham)
                            {
                                if (file != null && file.ContentLength > 0)
                                {
                                    string extension = Path.GetExtension(file.FileName);
                                    string maHinhAnh = $"HA{sttAnh.ToString("D2")}_{sAN_PHAM.Ma_San_Pham}";
                                    string fileName = maHinhAnh + extension;

                                    string targetFolder = Server.MapPath("~/Images");
                                    if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                                    string fullPath = Path.Combine(targetFolder, fileName);
                                    file.SaveAs(fullPath);

                                    var hinhAnhMoi = new HINH_ANH
                                    {
                                        Ma_Hinh_Anh = maHinhAnh,
                                        Duong_Dan_HA = fileName,
                                        Ma_San_Pham = sAN_PHAM.Ma_San_Pham
                                    };
                                    db.HINH_ANH.Add(hinhAnhMoi);
                                    sttAnh++;
                                }
                            }
                            db.SaveChanges();
                        }

                        if (maMau != null && maMau.Length > 0)
                        {
                            for (int i = 0; i < maMau.Length; i++)
                            {
                                int stt = i + 1;
                                string maBienThe = $"BT{stt.ToString("D2")}_{sAN_PHAM.Ma_San_Pham}";

                                var bienThe = new BIEN_THE_SP
                                {
                                    Ma_Bien_The = maBienThe,
                                    Ma_San_Pham = sAN_PHAM.Ma_San_Pham,
                                    SKU = sku?[i]?.Trim().ToUpper(),
                                    Ma_Mau = maMau[i],
                                    Ma_Dung_Luong = maDungLuong[i],
                                    Gia_Goc = giaGoc[i],
                                    So_Luong_Kho = slKho[i]
                                };
                                db.BIEN_THE_SP.Add(bienThe);
                            }
                            db.SaveChanges();
                        }

                        if (fileImportSpecs != null && fileImportSpecs.ContentLength > 0)
                        {
                            string fileExtension = Path.GetExtension(fileImportSpecs.FileName).ToLower();

                            if (fileExtension == ".txt")
                            {
                                using (StreamReader reader = new StreamReader(fileImportSpecs.InputStream))
                                {
                                    string line;
                                    int lineIndex = 0;
                                    while ((line = reader.ReadLine()) != null)
                                    {
                                        lineIndex++;
                                        if (lineIndex <= 3 || string.IsNullOrWhiteSpace(line)) continue;
                                        ProcessSpecLine(line, sAN_PHAM.Ma_San_Pham);
                                    }
                                }
                            }
                            else if (fileExtension == ".xlsx" || fileExtension == ".xls")
                            {
                                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                                using (var package = new ExcelPackage(fileImportSpecs.InputStream))
                                {
                                    ExcelWorksheet worksheet = package.Workbook.Worksheets[0];
                                    int rowCount = worksheet.Dimension?.Rows ?? 0;

                                    for (int row = 4; row <= rowCount; row++)
                                    {
                                        string key = worksheet.Cells[row, 1].Value?.ToString();
                                        string value = worksheet.Cells[row, 2].Value?.ToString();

                                        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value))
                                        {
                                            SaveSpecDetail(key, value, sAN_PHAM.Ma_San_Pham);
                                        }
                                    }
                                }
                            }
                            db.SaveChanges();
                        }

                        transaction.Commit();
                        TempData["SuccessMessage"] = "Thêm sản phẩm và cấu hình kỹ thuật thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Các trường bắt buộc không được để trống!!!");
                    }
                }
            }

            PopulateDropdowns(sAN_PHAM.Ma_Hang_SX, sAN_PHAM.Ma_Danh_Muc);
            return View(sAN_PHAM);
        }

        // GET: SAN_PHAM/Edit/5
        [HasPermission("CHINH_SUA_SAN_PHAM")]
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            SAN_PHAM sAN_PHAM = db.SAN_PHAM
                                .Include(s => s.BIEN_THE_SP.Select(b => b.MAU_SAC))
                                .Include(s => s.BIEN_THE_SP.Select(b => b.DUNGLUONG))
                                .Include(s => s.CHI_TIET_THONG_SO.Select(c => c.THONG_SO_KY_THUAT))
                                .FirstOrDefault(s => s.Ma_San_Pham == id);
            if (sAN_PHAM == null)
            {
                return HttpNotFound();
            }
            PopulateDropdowns(sAN_PHAM.Ma_Hang_SX, sAN_PHAM.Ma_Danh_Muc);
            return View(sAN_PHAM);
        }

        // POST: SAN_PHAM/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Ma_San_Pham,Ten_San_Pham,Mo_Ta,Ma_Hang_SX,Ma_Danh_Muc")] SAN_PHAM sAN_PHAM, string[] sku, string[] maMau, string[] maDungLuong, decimal[] giaGoc, int[] slKho, string[] oldImageIds, string[] oldImageActions, HttpPostedFileBase[] fileBoSungMoi, string[] maTSKT, string[] noiDungTSKT, HttpPostedFileBase fileImportSpecs, FormCollection formCollection)
        {
            // Danh sách theo dõi file vật lý để dọn rác nếu DB Rollback
            List<string> newlyCreatedPhysicalFiles = new List<string>();
            if (sku != null && sku.Length > 0)
            {
                var cleanedSkus = sku.Select(s => s?.Trim().ToUpper()).ToArray();

                // 1.1. Kiểm tra SKU rỗng
                for (int i = 0; i < cleanedSkus.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(cleanedSkus[i]))
                    {
                        ModelState.AddModelError("", $"Dòng biến thể thứ {i + 1} chưa nhập mã SKU!");
                    }
                }

                // 1.2. Kiểm tra trùng lặp SKU trên cùng 1 Form gửi lên
                var duplicateSkusInForm = cleanedSkus
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .GroupBy(s => s, StringComparer.OrdinalIgnoreCase)
                    .Where(g => g.Count() > 1)
                    .Select(g => g.Key)
                    .ToList();

                if (duplicateSkusInForm.Any())
                {
                    ModelState.AddModelError("", $"Mã SKU bị trùng lặp giữa các biến thể đang sửa: {string.Join(", ", duplicateSkusInForm)}");
                }

                // 1.3. Kiểm tra trùng lặp SKU với CSDL (Loại trừ các biến thể của chính sản phẩm đang sửa)
                var nonNullSkus = cleanedSkus.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().ToList();
                var existingSkisInDb = db.BIEN_THE_SP
                    .Where(b => b.Ma_San_Pham != sAN_PHAM.Ma_San_Pham && nonNullSkus.Contains(b.SKU))
                    .Select(b => b.SKU)
                    .ToList();

                if (existingSkisInDb.Any())
                {
                    ModelState.AddModelError("", $"Mã SKU đã tồn tại ở sản phẩm khác trên hệ thống: {string.Join(", ", existingSkisInDb)}");
                }
            }
            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 1. Cập nhật thông tin gốc sản phẩm
                        db.Entry(sAN_PHAM).State = EntityState.Modified;

                        string targetFolder = Server.MapPath("~/Images");
                        if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                        // 2. Xử lý ảnh cũ (DELETE / REPLACE)
                        if (oldImageIds != null)
                        {
                            for (int i = 0; i < oldImageIds.Length; i++)
                            {
                                string maHA = oldImageIds[i];
                                string action = oldImageActions[i];
                                var imgRecord = db.HINH_ANH.FirstOrDefault(h => h.Ma_Hinh_Anh == maHA);
                                if (imgRecord == null) continue;

                                if (action == "DELETE")
                                {
                                    string oldPath = Path.Combine(targetFolder, imgRecord.Duong_Dan_HA);
                                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);

                                    db.HINH_ANH.Remove(imgRecord);
                                }
                                else if (action == "REPLACE")
                                {
                                    string targetKey = "fileReplace_" + maHA;
                                    HttpPostedFileBase replaceFile = Request.Files[targetKey];

                                    if (replaceFile != null && replaceFile.ContentLength > 0)
                                    {
                                        string oldPath = Path.Combine(targetFolder, imgRecord.Duong_Dan_HA);
                                        if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);

                                        string ext = Path.GetExtension(replaceFile.FileName);
                                        // Thay thế ảnh cũ giữ nguyên mã ảnh để không lệch format
                                        string tempFileName = $"{maHA}{ext}";
                                        string fullPath = Path.Combine(targetFolder, tempFileName);

                                        replaceFile.SaveAs(fullPath);
                                        newlyCreatedPhysicalFiles.Add(fullPath);

                                        imgRecord.Duong_Dan_HA = tempFileName;
                                        db.Entry(imgRecord).State = EntityState.Modified;
                                    }
                                }
                            }
                            db.SaveChanges(); // Lưu đợt 1 sau khi xóa/sửa ảnh cũ
                        }

                        // 3. Thêm ảnh mới bổ sung (Tự động tính số thứ tự xx kế tiếp cho sản phẩm này)
                        if (fileBoSungMoi != null && fileBoSungMoi.Length > 0)
                        {
                            // Lấy tất cả mã hình ảnh hiện có của CÙNG sản phẩm này trong DB
                            var existingMaHA = db.HINH_ANH
                                                 .Where(h => h.Ma_San_Pham == sAN_PHAM.Ma_San_Pham)
                                                 .Select(h => h.Ma_Hinh_Anh)
                                                 .ToList();

                            // Tìm số thứ tự (xx) lớn nhất hiện tại của sản phẩm này
                            int maxStt = 0;
                            foreach (var ma in existingMaHA)
                            {
                                // Tách chuỗi lấy phần xx trước dấu '_' (Ví dụ: HA03_SP00001 -> xx = 3)
                                int underscoreIdx = ma.IndexOf('_');
                                if (underscoreIdx > 2)
                                {
                                    string xxStr = ma.Substring(2, underscoreIdx - 2); // Cắt từ sau 'HA' đến trước '_'
                                    int num;
                                    if (int.TryParse(xxStr, out num))
                                    {
                                        if (num > maxStt) maxStt = num;
                                    }
                                }
                            }

                            int nextStt = maxStt + 1; // Số thứ tự bắt đầu cho ảnh mới

                            foreach (var file in fileBoSungMoi)
                            {
                                if (file != null && file.ContentLength > 0)
                                {
                                    string nextMaHA = $"HA{nextStt.ToString("D2")}_{sAN_PHAM.Ma_San_Pham}";

                                    string ext = Path.GetExtension(file.FileName);
                                    string fileName = $"{nextMaHA}{ext}"; // Tên file: HA04_SP00001.jpg
                                    string fullPath = Path.Combine(targetFolder, fileName);
                                    // Lưu file vật lý vào thư mục ~/Images
                                    file.SaveAs(fullPath);
                                    newlyCreatedPhysicalFiles.Add(fullPath);
                                    // Thêm bản ghi mới vào CSDL
                                    var newImg = new HINH_ANH
                                    {
                                        Ma_Hinh_Anh = nextMaHA,
                                        Duong_Dan_HA = fileName,
                                        Ma_San_Pham = sAN_PHAM.Ma_San_Pham
                                    };
                                    db.HINH_ANH.Add(newImg);
                                    nextStt++; // Tăng STT cho ảnh tiếp theo trong lượt upload này
                                }
                            }
                            db.SaveChanges(); // Lưu các ảnh mới vào CSDL
                        }

                        // 5. Cập nhật biến thể sản phẩm
                        var oldVariants = db.BIEN_THE_SP.Where(v => v.Ma_San_Pham == sAN_PHAM.Ma_San_Pham).ToList();

                        if (maMau != null && maMau.Length > 0)
                        {
                            List<string> validMaBienTheFromUI = new List<string>();
                            for (int i = 0; i < maMau.Length; i++)
                            {
                                int stt = i + 1;
                                string maBienThe = $"BT{stt.ToString("D2")}_{sAN_PHAM.Ma_San_Pham}";
                                validMaBienTheFromUI.Add(maBienThe);
                                // Bước 1: Kiểm tra xem mã biến thể này ĐÃ TỒN TẠI trong tập "oldVariants" chưa
                                var existingVariant = oldVariants.FirstOrDefault(v => v.Ma_Bien_The == maBienThe);

                                if (existingVariant != null)
                                {
                                    // BƯỚC 2: NẾU ĐÃ CÓ -> CẬP NHẬT THÔNG TIN (Giữ nguyên Khóa chính/Khóa ngoại)
                                    existingVariant.SKU = sku?[i]?.Trim().ToUpper();
                                    existingVariant.Ma_Mau = maMau[i];
                                    existingVariant.Ma_Dung_Luong = maDungLuong[i];
                                    existingVariant.Gia_Goc = giaGoc[i];
                                    existingVariant.So_Luong_Kho = slKho[i];
                                }
                                else
                                {
                                    // BƯỚC 3: NẾU CHƯA CÓ -> THÊM MỚI TOÀN BỘ
                                    var newBienThe = new BIEN_THE_SP
                                    {
                                        Ma_Bien_The = maBienThe,
                                        Ma_San_Pham = sAN_PHAM.Ma_San_Pham,
                                        SKU = sku?[i]?.Trim().ToUpper(),
                                        Ma_Mau = maMau[i],
                                        Ma_Dung_Luong = maDungLuong[i],
                                        Gia_Goc = giaGoc[i],
                                        So_Luong_Kho = slKho[i]
                                    };
                                    db.BIEN_THE_SP.Add(newBienThe);
                                }
                            }

                            var variantsToDelete = oldVariants.Where(v => !validMaBienTheFromUI.Contains(v.Ma_Bien_The)).ToList();

                            foreach (var item in variantsToDelete)
                            {
                                // KIỂM TRA KHÓA NGOẠI: Biến thể này đã từng nằm trong chi tiết đơn hàng nào chưa?
                                bool hasConflict = db.Database.SqlQuery<int>(
                                    "SELECT COUNT(*) FROM CHI_TIET_DON_HANG WHERE Ma_Doi_Tuong = @p0", item.Ma_Bien_The
                                ).FirstOrDefault() > 0;

                                if (!hasConflict)
                                {
                                    db.BIEN_THE_SP.Remove(item);
                                }
                                else
                                {
                                    item.So_Luong_Kho = 0;
                                    db.Entry(item).State = EntityState.Modified;
                                }
                            }

                            db.SaveChanges();
                        }
                        // 6. Xử lý cập nhật thông số kỹ thuật
                        var oldSpecs = db.CHI_TIET_THONG_SO.Where(c => c.Ma_San_Pham == sAN_PHAM.Ma_San_Pham).ToList();
                        db.CHI_TIET_THONG_SO.RemoveRange(oldSpecs);

                        if (fileImportSpecs != null && fileImportSpecs.ContentLength > 0)
                        {
                            string fileExtension = Path.GetExtension(fileImportSpecs.FileName).ToLower();
                            if (fileExtension == ".txt")
                            {
                                using (StreamReader reader = new StreamReader(fileImportSpecs.InputStream))
                                {
                                    string line; int lineIdx = 0;
                                    while ((line = reader.ReadLine()) != null)
                                    {
                                        lineIdx++;
                                        if (lineIdx <= 3 || string.IsNullOrWhiteSpace(line)) continue;
                                        int colonIndex = line.IndexOf(':');
                                        if (colonIndex > 0)
                                        {
                                            string tenKey = line.Substring(0, colonIndex).Trim();
                                            string noiDungVal = line.Substring(colonIndex + 1).Trim();
                                            SaveSpecDetail(tenKey, noiDungVal, sAN_PHAM.Ma_San_Pham);
                                        }
                                    }
                                }
                            }
                            else if (fileExtension == ".xlsx" || fileExtension == ".xls")
                            {
                                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                                using (var package = new ExcelPackage(fileImportSpecs.InputStream))
                                {
                                    var ws = package.Workbook.Worksheets[0];
                                    int rows = ws.Dimension?.Rows ?? 0;
                                    for (int row = 4; row <= rows; row++)
                                    {
                                        string key = ws.Cells[row, 1].Value?.ToString();
                                        string val = ws.Cells[row, 2].Value?.ToString();
                                        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                                            SaveSpecDetail(key, val, sAN_PHAM.Ma_San_Pham);
                                    }
                                }
                            }
                        }
                        else if (maTSKT != null && maTSKT.Length > 0)
                        {
                            for (int i = 0; i < maTSKT.Length; i++)
                            {
                                string mTS = maTSKT[i];
                                string nDung = noiDungTSKT[i]?.Trim();

                                if (string.IsNullOrEmpty(nDung)) continue;

                                if (mTS.StartsWith("NEW_CUSTOM_SPEC_"))
                                {
                                    string tenThuocTinhMoi = mTS.Replace("NEW_CUSTOM_SPEC_", "").Trim();
                                    var thongSoHeThong = db.THONG_SO_KY_THUAT.FirstOrDefault(t => t.Ten_TSKT.ToLower() == tenThuocTinhMoi.ToLower());
                                    if (thongSoHeThong == null)
                                    {
                                        string lastMaTS = db.THONG_SO_KY_THUAT.OrderByDescending(t => t.Ma_TSKT).Select(t => t.Ma_TSKT).FirstOrDefault();
                                        mTS = AutoGenerateKey.CreateNextCode(lastMaTS, "TS", 6);

                                        var tsMoi = new THONG_SO_KY_THUAT { Ma_TSKT = mTS, Ten_TSKT = tenThuocTinhMoi };
                                        db.THONG_SO_KY_THUAT.Add(tsMoi);
                                    }
                                    else
                                    {
                                        mTS = thongSoHeThong.Ma_TSKT;
                                    }
                                }

                                var chiTiet = new CHI_TIET_THONG_SO
                                {
                                    Ma_San_Pham = sAN_PHAM.Ma_San_Pham,
                                    Ma_TSKT = mTS,
                                    Noi_Dung = nDung
                                };
                                db.CHI_TIET_THONG_SO.Add(chiTiet);
                            }
                        }

                        db.SaveChanges();
                        transaction.Commit();

                        TempData["SuccessMessage"] = "Cập nhật sản phẩm thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (System.Data.Entity.Validation.DbEntityValidationException dbEx)
                    {
                        transaction.Rollback();
                        CleanPhysicalFiles(newlyCreatedPhysicalFiles);

                        foreach (var validationErrors in dbEx.EntityValidationErrors)
                        {
                            foreach (var validationError in validationErrors.ValidationErrors)
                            {
                                ModelState.AddModelError("", $"Bảng [{validationErrors.Entry.Entity.GetType().BaseType.Name}] - Cột [{validationError.PropertyName}]: {validationError.ErrorMessage}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        var msg = ex.ToString();

                        if (ex.InnerException != null)
                            msg += "\n\n" + ex.InnerException.ToString();

                        if (ex.InnerException?.InnerException != null)
                            msg += "\n\n" + ex.InnerException.InnerException.ToString();

                        ModelState.AddModelError("", msg);
                    }
                }
            }
            var originalDbProduct = db.SAN_PHAM
        .Include(s => s.BIEN_THE_SP.Select(b => b.MAU_SAC))
        .Include(s => s.BIEN_THE_SP.Select(b => b.DUNGLUONG))
        .Include(s => s.HINH_ANH)
        .Include(s => s.CHI_TIET_THONG_SO.Select(c => c.THONG_SO_KY_THUAT))
        .FirstOrDefault(s => s.Ma_San_Pham == sAN_PHAM.Ma_San_Pham);

            if (originalDbProduct != null)
            {
                // Gán lại các bảng liên kết từ Database vào Model trả về View
                sAN_PHAM.BIEN_THE_SP = originalDbProduct.BIEN_THE_SP;
                sAN_PHAM.HINH_ANH = originalDbProduct.HINH_ANH;
                sAN_PHAM.CHI_TIET_THONG_SO = originalDbProduct.CHI_TIET_THONG_SO;
            }
            PopulateDropdowns(sAN_PHAM.Ma_Hang_SX, sAN_PHAM.Ma_Danh_Muc);
            return View(sAN_PHAM);
        }

        private void CleanPhysicalFiles(List<string> filePaths)
        {
            foreach (string filePath in filePaths)
            {
                if (System.IO.File.Exists(filePath))
                {
                    try { System.IO.File.Delete(filePath); } catch { }
                }
            }
        }
        private void SaveSpecDetail(string tenKey, string noiDungVal, string maSanPham)
        {
            if (string.IsNullOrWhiteSpace(tenKey) || string.IsNullOrWhiteSpace(noiDungVal)) return;

            tenKey = tenKey.Trim();
            string tenKeyLower = tenKey.ToLower();

            // 1. Tìm trên bộ nhớ đệm tạm thời (Local) trước, sau đó mới tìm dưới DB
            var ts = db.THONG_SO_KY_THUAT.Local.FirstOrDefault(t => t.Ten_TSKT.ToLower() == tenKeyLower)
                     ?? db.THONG_SO_KY_THUAT.FirstOrDefault(t => t.Ten_TSKT.ToLower() == tenKeyLower);

            string maTS = "";

            if (ts == null)
            {
                // 2. LẤY MÃ LỚN NHẤT ĐANG CÓ Ở CẢ LOCAL VÀ DATABASE (Sửa tận gốc lỗi trùng mã tự sinh)
                var maxMaTSLocal = db.THONG_SO_KY_THUAT.Local.Select(t => t.Ma_TSKT).OrderByDescending(m => m).FirstOrDefault();
                var maxMaTSDb = db.THONG_SO_KY_THUAT.OrderByDescending(t => t.Ma_TSKT).Select(t => t.Ma_TSKT).FirstOrDefault();

                string lastMaTS = string.Compare(maxMaTSLocal, maxMaTSDb) > 0 ? maxMaTSLocal : maxMaTSDb;

                // Sinh mã kế tiếp (Ví dụ: lượt 1 ra TS0006, lượt 2 lấy TS0006 tính tiếp ra TS0007)
                maTS = AutoGenerateKey.CreateNextCode(lastMaTS, "TS", 6);

                var newTs = new THONG_SO_KY_THUAT { Ma_TSKT = maTS, Ten_TSKT = tenKey };
                db.THONG_SO_KY_THUAT.Add(newTs);
            }
            else
            {
                maTS = ts.Ma_TSKT;
            }

            // 3. Kiểm tra trùng lặp bản ghi chi tiết để an toàn tuyệt đối
            var existingDetail = db.CHI_TIET_THONG_SO.Local.FirstOrDefault(c => c.Ma_San_Pham == maSanPham && c.Ma_TSKT == maTS);

            if (existingDetail != null)
            {
                existingDetail.Noi_Dung += ", " + noiDungVal.Trim();
            }
            else
            {
                var chiTiet = new CHI_TIET_THONG_SO
                {
                    Ma_San_Pham = maSanPham,
                    Ma_TSKT = maTS,
                    Noi_Dung = noiDungVal.Trim()
                };
                db.CHI_TIET_THONG_SO.Add(chiTiet);
            }
        }
        // POST: SAN_PHAM/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("XOA_SP")]
        public ActionResult DeleteConfirmed(string id)
        {
            SAN_PHAM sAN_PHAM = db.SAN_PHAM.Find(id);
            try
            {
                db.SAN_PHAM.Remove(sAN_PHAM);
                db.SaveChanges();
                TempData["SuccessMessage"] = "Xóa sản phẩm thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa sản phẩm: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // THÊM MỚI TẠI ĐÂY: API GET trả về JSON toàn bộ danh mục thông số kỹ thuật hiện có cho AJAX trên View gọi lên
        [HttpGet]
        public JsonResult GetSystemTechnicalSpecs()
        {
            var list = db.THONG_SO_KY_THUAT
                         .OrderBy(t => t.Ten_TSKT)
                         .Select(t => new { Value = t.Ma_TSKT, Text = t.Ten_TSKT })
                         .ToList();
            return Json(list, JsonRequestBehavior.AllowGet);
        }

        // Hàm bổ trợ (Helper) dùng chung để tải dữ liệu Dropdown
        private void PopulateDropdowns(object selectedHang = null, object selectedDanhMuc = null)
        {
            var danhSachHang = db.HANG_SAN_XUAT.OrderBy(x => x.Ten_Hang_SX).ToList();
            ViewBag.Ma_Hang_SX = new SelectList(danhSachHang, "Ma_Hang_SX", "Ten_Hang_SX", selectedHang);

            var danhSachDM = db.DANH_MUC.OrderBy(x => x.Ten_Danh_Muc).ToList();
            ViewBag.Ma_Danh_Muc = new SelectList(danhSachDM, "Ma_Danh_Muc", "Ten_Danh_Muc", selectedDanhMuc);
            ViewBag.ListMauSac = db.MAU_SAC.ToList();
            ViewBag.ListDungLuong = db.DUNGLUONG.ToList();
        }

        // Hàm phụ trợ 1: Cắt chuỗi phân tách dấu hai chấm từ file text
        private void ProcessSpecLine(string line, string maSanPham)
        {
            int colonIndex = line.IndexOf(':');
            if (colonIndex > 0)
            {
                string tenTSKT = line.Substring(0, colonIndex).Trim();
                string noiDung = line.Substring(colonIndex + 1).Trim();

                if (!string.IsNullOrEmpty(tenTSKT) && !string.IsNullOrEmpty(noiDung))
                {
                    SaveSpecDetail(tenTSKT, noiDung, maSanPham);
                }
            }
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}