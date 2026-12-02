using PagedList;
using System;
using System.Collections.Generic;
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
    public class COMBOesController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: COMBOes
        public ActionResult Index(string searchString, int? page)
        {
            var comboes = db.COMBO.Include(c => c.DANH_MUC).AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                comboes = comboes.Where(c => c.Ten_Com_Bo.Contains(searchString));
            }

            ViewBag.CurrentSearch = searchString;
            comboes = comboes.OrderBy(c => c.Ma_Com_Bo);

            int pageSize = 5;
            int pageNumber = (page ?? 1);
            return View(comboes.ToPagedList(pageNumber, pageSize));
        }

        // GET: COMBOes/Details/CB00001
        [HasPermission("XEM_CHI_TIET_COMBO")]
        public ActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // Nạp sẵn toàn bộ các quan hệ dữ liệu liên quan qua Include
            COMBO combo = db.COMBO
                .Include(c => c.DANH_MUC)
                .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
                .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
                .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
                .FirstOrDefault(c => c.Ma_Com_Bo == id);

            if (combo == null)
            {
                return HttpNotFound();
            }

            return View(combo);
        }
        // GET: COMBOes/Create
        [HttpGet]
        [HasPermission("THEM_MOI_COMBO")]
        public ActionResult Create()
        {
            string lastMaCB = db.COMBO
                .OrderByDescending(x => x.Ma_Com_Bo)
                .Select(x => x.Ma_Com_Bo)
                .FirstOrDefault();

            string nextMaCB = AutoGenerateKey.CreateNextCode(lastMaCB, "CB", 7);

            COMBO comboMoi = new COMBO
            {
                Ma_Com_Bo = nextMaCB
            };

            PopulateDropdowns();
            return View(comboMoi);
        }

        // POST: COMBOes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            [Bind(Include = "Ma_Com_Bo,Ten_Com_Bo,Mo_Ta,Gia_Ban")] COMBO combo,
            HttpPostedFileBase fileBanner,
            string[] maBienThe, int[] soLuong)
        {
            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        combo.Ma_Danh_Muc = "COMBO";
                        // 1. Xử lý Upload ảnh đại diện Combo
                        if (fileBanner != null && fileBanner.ContentLength > 0)
                        {
                            string extension = Path.GetExtension(fileBanner.FileName);
                            string fileName = $"{combo.Ma_Com_Bo}{extension}";

                            string targetFolder = Server.MapPath("~/Images");
                            if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                            string fullPath = Path.Combine(targetFolder, fileName);
                            fileBanner.SaveAs(fullPath);

                            combo.Hinh_Anh = fileName;
                        }

                        db.COMBO.Add(combo);
                        db.SaveChanges();

                        // 2. Thêm danh sách biến thể thành phần vào CHI_TIET_COMBO
                        if (maBienThe != null && maBienThe.Length > 0)
                        {
                            var dictChiTiet = new Dictionary<string, int>();

                            for (int i = 0; i < maBienThe.Length; i++)
                            {
                                string maBT = maBienThe[i];
                                if (string.IsNullOrEmpty(maBT)) continue;

                                int sl = (soLuong != null && soLuong.Length > i) ? soLuong[i] : 1;
                                // Nếu bị trùng mã biến thể thì tự cộng dồn số lượng
                                if (dictChiTiet.ContainsKey(maBT))
                                {
                                    dictChiTiet[maBT] += sl;
                                }
                                else
                                {
                                    dictChiTiet[maBT] = sl;
                                }
                            }

                            foreach (var item in dictChiTiet)
                            {
                                var chiTiet = new CHI_TIET_COMBO
                                {
                                    Ma_Com_Bo = combo.Ma_Com_Bo,
                                    Ma_Bien_The = item.Key,
                                    So_Luong = item.Value
                                };
                                db.CHI_TIET_COMBO.Add(chiTiet);
                            }
                            db.SaveChanges();
                        }

                        transaction.Commit();
                        TempData["SuccessMessage"] = "Thêm mới gói Combo thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Các trường bắt buộc không được để trống!!!");
                    }
                }
            }
            PopulateDropdowns();
            return View(combo);
        }

        // GET: COMBOes/Edit/CB00001
        [HasPermission("CHINH_SUA_COMBO")]
        public ActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            COMBO combo = db.COMBO
                .Include(c => c.CHI_TIET_COMBO)
                .FirstOrDefault(c => c.Ma_Com_Bo == id);

            if (combo == null)
            {
                return HttpNotFound();
            }

            PopulateDropdowns();
            return View(combo);
        }

        // POST: COMBOes/Edit/CB00001
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            [Bind(Include = "Ma_Com_Bo,Ten_Com_Bo,Mo_Ta,Hinh_Anh,Gia_Ban")] COMBO combo,
            HttpPostedFileBase fileBanner,
            string[] maBienThe, int[] soLuong)
        {
            List<string> newlyCreatedFiles = new List<string>();

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        combo.Ma_Danh_Muc = "COMBO";
                        // 1. Cập nhật ảnh đại diện mới nếu có chọn file
                        if (fileBanner != null && fileBanner.ContentLength > 0)
                        {
                            string targetFolder = Server.MapPath("~/Images");
                            if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                            // Xóa ảnh cũ nếu có
                            if (!string.IsNullOrEmpty(combo.Hinh_Anh))
                            {
                                string oldPath = Path.Combine(targetFolder, combo.Hinh_Anh);
                                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                            }

                            string extension = Path.GetExtension(fileBanner.FileName);
                            string fileName = $"{combo.Ma_Com_Bo}_{extension}";
                            string fullPath = Path.Combine(targetFolder, fileName);

                            fileBanner.SaveAs(fullPath);
                            newlyCreatedFiles.Add(fullPath);

                            combo.Hinh_Anh = fileName;
                        }

                        // 2. Cập nhật thông tin gốc Combo
                        db.Entry(combo).State = EntityState.Modified;

                        // Giữ nguyên ảnh cũ nếu không chọn file mới
                        if (fileBanner == null || fileBanner.ContentLength == 0)
                        {
                            db.Entry(combo).Property(x => x.Hinh_Anh).IsModified = false;
                        }

                        db.SaveChanges();

                        // 3. Cập nhật danh sách Chi tiết Combo (Xóa danh sách cũ & Thêm mới)
                        var oldDetails = db.CHI_TIET_COMBO.Where(x => x.Ma_Com_Bo == combo.Ma_Com_Bo).ToList();
                        db.CHI_TIET_COMBO.RemoveRange(oldDetails);
                        db.SaveChanges();
                        if (maBienThe != null && maBienThe.Length > 0)
                        {
                            var dictChiTiet = new Dictionary<string, int>();

                            for (int i = 0; i < maBienThe.Length; i++)
                            {
                                string maBT = maBienThe[i];
                                if (string.IsNullOrEmpty(maBT)) continue;

                                int sl = (soLuong != null && soLuong.Length > i) ? soLuong[i] : 1;

                                // Gán giá trị số lượng mới nhất từ Client gửi lên
                                dictChiTiet[maBT] = sl;
                            }

                            // Lưu các bản ghi chi tiết đã làm sạch vào CSDL
                            foreach (var item in dictChiTiet)
                            {
                                var chiTiet = new CHI_TIET_COMBO
                                {
                                    Ma_Com_Bo = combo.Ma_Com_Bo,
                                    Ma_Bien_The = item.Key,
                                    So_Luong = item.Value
                                };
                                db.CHI_TIET_COMBO.Add(chiTiet);
                            }
                            db.SaveChanges();
                        }
                        transaction.Commit();

                        TempData["SuccessMessage"] = "Cập nhật thông tin Combo thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        CleanPhysicalFiles(newlyCreatedFiles);
                        ModelState.AddModelError("", "Các trường bắt buộc không được để trống!!!");
                    }
                }
            }
            PopulateDropdowns();
            return View(combo);
        }

        // POST: COMBOes/Delete/CB00001
        [HttpPost]
        [ValidateAntiForgeryToken]
        [HasPermission("XOA_COMBO")]
        public ActionResult DeleteConfirmed(string id)
        {
            COMBO combo = db.COMBO.Find(id);
            if (combo == null)
            {
                TempData["ErrorMessage"] = "Không tìm thấy Combo cần xóa!";
                return RedirectToAction("Index");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // 1. Kiểm tra ràng buộc khóa ngoại trong đơn hàng (Chi tiết đơn hàng Polymorphic)
                    bool hasOrderConflict = db.CHI_TIET_DON_HANG
                        .Any(ct => ct.Ma_Doi_Tuong == id && ct.Loai_Doi_Tuong == "COMBO");

                    if (hasOrderConflict)
                    {
                        TempData["ErrorMessage"] = "Không thể xóa Combo này vì đã từng có trong đơn hàng của hệ thống!";
                        return RedirectToAction("Index");
                    }

                    // 2. Xóa các liên kết khuyến mãi nếu có (CTKM_SAN_PHAM)
                    var kmItems = db.CTKM_SAN_PHAM.Where(x => x.Ma_Doi_Tuong == id && x.Loai_Doi_Tuong == "COMBO").ToList();
                    if (kmItems.Any())
                    {
                        db.CTKM_SAN_PHAM.RemoveRange(kmItems);
                    }

                    // 3. Xóa chi tiết thành phần Combo
                    var chiTiets = db.CHI_TIET_COMBO.Where(x => x.Ma_Com_Bo == id).ToList();
                    if (chiTiets.Any())
                    {
                        db.CHI_TIET_COMBO.RemoveRange(chiTiets);
                    }

                    // 4. Xóa Combo & Ảnh vật lý
                    string imgName = combo.Hinh_Anh;
                    db.COMBO.Remove(combo);
                    db.SaveChanges();

                    transaction.Commit();

                    if (!string.IsNullOrEmpty(imgName))
                    {
                        string imagePath = Path.Combine(Server.MapPath("~/Images"), imgName);
                        if (System.IO.File.Exists(imagePath)) System.IO.File.Delete(imagePath);
                    }

                    TempData["SuccessMessage"] = "Xóa gói Combo thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa Combo: " + ex.Message;
                    return RedirectToAction("Index");
                }
            }
        }

        #region Helper Methods

        private void PopulateDropdowns()
        {

            // Tải danh sách tất cả biến thể sản phẩm cho Modal chọn sản phẩm ghép vào Combo
            var listBienTheSelect = (from bt in db.BIEN_THE_SP
                                     join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                                     select new
                                     {
                                         Ma_Bien_The = bt.Ma_Bien_The,
                                         Ten_Hien_Thi = sp.Ten_San_Pham + " - " + (bt.MAU_SAC.Ten_Mau == "None" ? "" : bt.MAU_SAC.Ten_Mau) + " " + (bt.DUNGLUONG.Dung_Luong == "None" ? "" : bt.DUNGLUONG.Dung_Luong) + " (" + bt.Ma_Bien_The + ")"
                                     }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.ListBienTheSanPham = new SelectList(listBienTheSelect, "Ma_Bien_The", "Ten_Hien_Thi");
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

        #endregion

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