using PagedList;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class CT_KHUYEN_MAIController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // GET: CT_KHUYEN_MAI
        public ActionResult Index(string searchString, int? page)
        {
            var danhSachCTKM = db.CT_KHUYEN_MAI.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                searchString = searchString.Trim();
                // Tìm kiếm gần đúng theo Tên chương trình khuyến mãi
                danhSachCTKM = danhSachCTKM.Where(x => x.Ten_CTKM.Contains(searchString));
            }
            ViewBag.CurrentSearch = searchString;
            danhSachCTKM = danhSachCTKM.OrderBy(d => d.Ma_CTKM);
            int pageSize = 5;                  // Số lượng dòng hiển thị trên mỗi trang
            int pageNumber = (page ?? 1);
            return View(danhSachCTKM.ToPagedList(pageNumber, pageSize));
        }

        // GET: CT_KHUYEN_MAI/Details/5
        public ActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            var ctKhuyenMai = db.CT_KHUYEN_MAI
                                .Include("CTKM_SAN_PHAM")
                                .FirstOrDefault(x => x.Ma_CTKM == id);

            if (ctKhuyenMai == null)
            {
                return HttpNotFound();
            }

            var viewModel = new ChiTietKhuyenMaiViewModel
            {
                KhuyenMai = ctKhuyenMai,
                DanhSachBienThe = new List<BienTheKhuyenMaiItem>(),
                DanhSachCombo = new List<ComboKhuyenMaiItem>()
            };

            var dsMaBienThe = ctKhuyenMai.CTKM_SAN_PHAM
                .Where(x => x.Loai_Doi_Tuong == "BIEN_THE")
                .ToList();

            var dsMaCombo = ctKhuyenMai.CTKM_SAN_PHAM
                .Where(x => x.Loai_Doi_Tuong == "COMBO")
                .ToList();

            // 1. Tải thông tin Biến thể sản phẩm áp dụng KM
            if (dsMaBienThe.Any())
            {
                var listMaBT = dsMaBienThe.Select(x => x.Ma_Doi_Tuong).ToList();
                var queryBienThe = (from bt in db.BIEN_THE_SP
                                    join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                                    where listMaBT.Contains(bt.Ma_Bien_The)
                                    select new { bt, sp }).ToList();

                foreach (var item in queryBienThe)
                {
                    var kmItem = dsMaBienThe.FirstOrDefault(x => x.Ma_Doi_Tuong == item.bt.Ma_Bien_The);
                    decimal giaGoc = item.bt.Gia_Goc;
                    decimal mucGiam = kmItem?.Muc_Giam_Gia ?? 0;
                    string donVi = kmItem?.Don_Vi ?? "%";
                    decimal giaKM = giaGoc;

                    // Xử lý tính toán theo Đơn vị tính (%) hoặc (Đồng)
                    if (donVi == "%")
                    {
                        giaKM = giaGoc - (giaGoc * (mucGiam / 100m));
                    }
                    else
                    {
                        giaKM = giaGoc - mucGiam;
                    }

                    if (giaKM < 0) giaKM = 0;

                    string tenMau = item.bt.MAU_SAC != null ? item.bt.MAU_SAC.Ten_Mau : "";
                    string dungLuong = item.bt.DUNGLUONG != null ? item.bt.DUNGLUONG.Dung_Luong : "";
                    string tenBienThe = (tenMau + " " + dungLuong).Trim();

                    viewModel.DanhSachBienThe.Add(new BienTheKhuyenMaiItem
                    {
                        Ma_Bien_The = item.bt.Ma_Bien_The,
                        Ten_San_Pham = item.sp.Ten_San_Pham,
                        Ten_Bien_The = string.IsNullOrEmpty(tenBienThe) ? "Mặc định" : tenBienThe,
                        Hinh_Anh = item.sp.HINH_ANH.Select(ha => ha.Duong_Dan_HA).FirstOrDefault(),
                        Gia_Goc = giaGoc,
                        Gia_Khuyen_Mai = giaKM,
                        Muc_Giam = (double)mucGiam,
                        Don_Vi = donVi
                    });
                }
            }

            // 2. Tải thông tin Combo áp dụng KM
            if (dsMaCombo.Any())
            {
                var listMaCB = dsMaCombo.Select(x => x.Ma_Doi_Tuong).ToList();
                var queryCombo = db.COMBO.Where(x => listMaCB.Contains(x.Ma_Com_Bo)).ToList();

                foreach (var cb in queryCombo)
                {
                    var kmItem = dsMaCombo.FirstOrDefault(x => x.Ma_Doi_Tuong == cb.Ma_Com_Bo);
                    decimal giaGoc = cb.Gia_Ban;
                    decimal mucGiam = kmItem?.Muc_Giam_Gia ?? 0;
                    string donVi = kmItem?.Don_Vi ?? "%";
                    decimal giaKM = giaGoc;

                    if (donVi == "%")
                    {
                        giaKM = giaGoc - (giaGoc * (mucGiam / 100m));
                    }
                    else
                    {
                        giaKM = giaGoc - mucGiam;
                    }

                    if (giaKM < 0) giaKM = 0;

                    viewModel.DanhSachCombo.Add(new ComboKhuyenMaiItem
                    {
                        Ma_Com_Bo = cb.Ma_Com_Bo,
                        Ten_Com_Bo = cb.Ten_Com_Bo,
                        Hinh_Anh = cb.Hinh_Anh,
                        Gia_Goc_Combo = giaGoc,
                        Gia_Khuyen_Mai = giaKM,
                        Muc_Giam = (double)mucGiam,
                        Don_Vi = donVi
                    });
                }
            }

            return View(viewModel);
        }
        // GET: CT_KHUYEN_MAI/Create
        public ActionResult Create()
        {
            // 1. Tìm mã chương trình khuyến mãi lớn nhất để tự tăng (Ví dụ độ dài 6 ký tự: KM0001)
            string lastMaKM = db.CT_KHUYEN_MAI
                                .OrderByDescending(x => x.Ma_CTKM)
                                .Select(x => x.Ma_CTKM)
                                .FirstOrDefault();

            string nextMaKM = AutoGenerateKey.CreateNextCode(lastMaKM, "KM", 6);

            // 2. Gán mã mặc định vào model
            CT_KHUYEN_MAI moi = new CT_KHUYEN_MAI();
            moi.Ma_CTKM = nextMaKM;
            var dsBienThe = (from bt in db.BIEN_THE_SP
                             join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                             select new
                             {
                                 Ma_Doi_Tuong = bt.Ma_Bien_The,
                                 Ten_Hien_Thi = sp.Ten_San_Pham + " - " + (bt.MAU_SAC.Ten_Mau ?? "") + " " + (bt.DUNGLUONG.Dung_Luong ?? "")
                             }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsBienThe = new SelectList(dsBienThe, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            // 4. Chuẩn bị danh sách Combo cho Dropdown/Modal
            var dsCombo = db.COMBO
                            .Select(cb => new
                            {
                                Ma_Doi_Tuong = cb.Ma_Com_Bo,
                                Ten_Hien_Thi = "[COMBO] " + cb.Ten_Com_Bo
                            }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsCombo = new SelectList(dsCombo, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            return View(moi);
        }

        // POST: CT_KHUYEN_MAI/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            [Bind(Include = "Ma_CTKM,Ten_CTKM,Noi_Dung_CT,Dieu_Khoan,Ngay_Bat_Dau_CT,Ngay_Ket_Thuc_CT")] CT_KHUYEN_MAI cT_KHUYEN_MAI,
            HttpPostedFileBase fileBanner,
            List<CTKM_SAN_PHAM> list_CTKM_SP)
        {
            if (cT_KHUYEN_MAI.Ngay_Bat_Dau_CT != null && cT_KHUYEN_MAI.Ngay_Ket_Thuc_CT != null)
            {
                if (!checkTime(cT_KHUYEN_MAI.Ngay_Bat_Dau_CT, cT_KHUYEN_MAI.Ngay_Ket_Thuc_CT))
                {
                    ModelState.AddModelError("Ngay_Bat_Dau_CT", "Ngày bắt đầu chương trình phải trước ngày kết thúc!");
                }
            }

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 1. Xử lý ảnh Banner
                        if (fileBanner != null && fileBanner.ContentLength > 0)
                        {
                            string extension = Path.GetExtension(fileBanner.FileName);
                            string fileName = $"BN_{cT_KHUYEN_MAI.Ma_CTKM}{extension}";

                            string targetFolder = Server.MapPath("~/Images");
                            if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                            string fullPath = Path.Combine(targetFolder, fileName);
                            fileBanner.SaveAs(fullPath);

                            cT_KHUYEN_MAI.Anh_Banner = fileName;
                        }
                        else
                        {
                            // Đảm bảo không bị null nếu thuộc tính Anh_Banner không cho phép null trong DB
                            cT_KHUYEN_MAI.Anh_Banner = cT_KHUYEN_MAI.Anh_Banner ?? "";
                        }

                        // 2. Lưu thông tin chương trình khuyến mãi
                        db.CT_KHUYEN_MAI.Add(cT_KHUYEN_MAI);
                        db.SaveChanges();

                        // 3. Lưu danh sách sản phẩm/combo áp dụng khuyến mãi
                        if (list_CTKM_SP != null && list_CTKM_SP.Count > 0)
                        {
                            foreach (var item in list_CTKM_SP)
                            {
                                if (string.IsNullOrEmpty(item.Ma_Doi_Tuong)) continue;

                                if (item.Don_Vi == "%" && item.Muc_Giam_Gia > 100)
                                {
                                    throw new Exception($"Mức giảm giá của đối tượng {item.Ma_Doi_Tuong} vượt quá 100%!");
                                }

                                item.Ma_CTKM = cT_KHUYEN_MAI.Ma_CTKM;
                                if (string.IsNullOrEmpty(item.Loai_Doi_Tuong))
                                {
                                    item.Loai_Doi_Tuong = "BIEN_THE";
                                }

                                db.CTKM_SAN_PHAM.Add(item);
                            }
                            db.SaveChanges();
                        }

                        transaction.Commit();
                        TempData["SuccessMessage"] = "Thêm mới chương trình khuyến mãi và danh sách sản phẩm thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (DbEntityValidationException dbEx)
                    {
                        transaction.Rollback();

                        // Bắt chi tiết lỗi Validation để hiển thị rõ nguyên nhân
                        var errorMessages = dbEx.EntityValidationErrors
                            .SelectMany(x => x.ValidationErrors)
                            .Select(x => $"[Trường '{x.PropertyName}']: {x.ErrorMessage}");

                        string fullError = string.Join("<br/>", errorMessages);
                        ModelState.AddModelError("", "Lỗi ràng buộc dữ liệu:<br/>" + fullError);
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Đã xảy ra lỗi hệ thống khi lưu dữ liệu: " + ex.Message);
                    }
                }
            }

            PopulateDropdowns();
            return View(cT_KHUYEN_MAI);
        }

        // GET: CT_KHUYEN_MAI/Edit/5
        public ActionResult Edit(string id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            CT_KHUYEN_MAI cT_KHUYEN_MAI = db.CT_KHUYEN_MAI
                                            .Include(x => x.CTKM_SAN_PHAM)
                                            .FirstOrDefault(x => x.Ma_CTKM == id);

            if (cT_KHUYEN_MAI == null)
            {
                return HttpNotFound();
            }

            var dsBienThe = (from bt in db.BIEN_THE_SP
                             join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                             select new
                             {
                                 Ma_Doi_Tuong = bt.Ma_Bien_The,
                                 Ten_Hien_Thi = sp.Ten_San_Pham + " - " + (bt.MAU_SAC.Ten_Mau ?? "") + " " + (bt.DUNGLUONG.Dung_Luong ?? "")
                             }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsBienThe = new SelectList(dsBienThe, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            var dsCombo = db.COMBO
                            .Select(cb => new
                            {
                                Ma_Doi_Tuong = cb.Ma_Com_Bo,
                                Ten_Hien_Thi = "[COMBO] " + cb.Ten_Com_Bo
                            }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsCombo = new SelectList(dsCombo, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            return View(cT_KHUYEN_MAI);
        }

        // POST: CT_KHUYEN_MAI/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Ma_CTKM,Ten_CTKM,Noi_Dung_CT,Dieu_Khoan,Anh_Banner,Ngay_Bat_Dau_CT,Ngay_Ket_Thuc_CT")] CT_KHUYEN_MAI cT_KHUYEN_MAI, HttpPostedFileBase fileBanner, List<CTKM_SAN_PHAM> list_CTKM_SP)
        {
            if (cT_KHUYEN_MAI.Ngay_Bat_Dau_CT != null && cT_KHUYEN_MAI.Ngay_Ket_Thuc_CT != null)
            {
                if (!checkTime(cT_KHUYEN_MAI.Ngay_Bat_Dau_CT, cT_KHUYEN_MAI.Ngay_Ket_Thuc_CT))
                {
                    ModelState.AddModelError("Ngay_Bat_Dau_CT", "Ngày bắt đầu chương trình phải trước ngày kết thúc!");
                }
            }
            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        // 1. Xử lý lưu tệp tin ảnh Banner nếu có chọn file mới
                        if (fileBanner != null && fileBanner.ContentLength > 0)
                        {
                            string extension = Path.GetExtension(fileBanner.FileName);
                            string fileName = $"BN_{cT_KHUYEN_MAI.Ma_CTKM}{extension}";

                            string targetFolder = Server.MapPath("~/Images");
                            if (!Directory.Exists(targetFolder)) Directory.CreateDirectory(targetFolder);

                            string fullPath = Path.Combine(targetFolder, fileName);
                            fileBanner.SaveAs(fullPath);

                            cT_KHUYEN_MAI.Anh_Banner = fileName;
                        }

                        // 2. Cập nhật thông tin gốc chương trình khuyến mãi
                        db.Entry(cT_KHUYEN_MAI).State = EntityState.Modified;

                        if (fileBanner == null || fileBanner.ContentLength == 0)
                        {
                            db.Entry(cT_KHUYEN_MAI).Property(x => x.Anh_Banner).IsModified = false;
                        }
                        db.SaveChanges();

                        // Đảm bảo list nhận từ Client không bị null
                        if (list_CTKM_SP == null)
                        {
                            list_CTKM_SP = new List<CTKM_SAN_PHAM>();
                        }

                        // 3. THỰC HIỆN ĐỒNG BỘ DỮ LIỆU (SYNC / UPSERT)
                        // Bước 3.1: Lấy danh sách sản phẩm hiện đang có trong Database của chiến dịch này
                        var oldProducts = db.CTKM_SAN_PHAM.Where(x => x.Ma_CTKM == cT_KHUYEN_MAI.Ma_CTKM).ToList();

                        // Bước 3.2: Tìm và XÓA các sản phẩm không còn nằm trong danh sách mới
                        var productsToDelete = oldProducts
                            .Where(old => !list_CTKM_SP.Any(news => news.Ma_Doi_Tuong == old.Ma_Doi_Tuong && news.Loai_Doi_Tuong == old.Loai_Doi_Tuong)).ToList();

                        if (productsToDelete.Count > 0)
                        {
                            db.CTKM_SAN_PHAM.RemoveRange(productsToDelete);
                        }

                        // Bước 3.3: THÊM MỚI hoặc CẬP NHẬT các sản phẩm còn lại từ Client gửi lên
                        foreach (var item in list_CTKM_SP)
                        {
                            if (item.Don_Vi == "%" && item.Muc_Giam_Gia > 100)
                            {
                                throw new Exception("Mức giảm giá phần trăm (%) không được vượt quá 100%!");
                            }
                            if (string.IsNullOrEmpty(item.Loai_Doi_Tuong))
                            {
                                item.Loai_Doi_Tuong = "BIEN_THE";
                            }
                            var existingProduct = oldProducts
                                .FirstOrDefault(x => x.Ma_Doi_Tuong == item.Ma_Doi_Tuong && x.Loai_Doi_Tuong == item.Loai_Doi_Tuong);

                            if (existingProduct != null)
                            {
                                existingProduct.Muc_Giam_Gia = item.Muc_Giam_Gia;
                                existingProduct.Don_Vi = item.Don_Vi;
                                db.Entry(existingProduct).State = EntityState.Modified;
                            }
                            else
                            {
                                item.Ma_CTKM = cT_KHUYEN_MAI.Ma_CTKM;
                                db.CTKM_SAN_PHAM.Add(item);
                            }
                        }

                        db.SaveChanges();
                        transaction.Commit();

                        TempData["SuccessMessage"] = "Cập nhật chương trình khuyến mãi và danh sách sản phẩm thành công!";
                        return RedirectToAction("Index");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Đã xảy ra lỗi khi cập nhật dữ liệu: " + ex.Message);
                    }
                }
            }
            try
            {
                if (db.Entry(cT_KHUYEN_MAI).State == EntityState.Detached)
                {
                    db.CT_KHUYEN_MAI.Attach(cT_KHUYEN_MAI);
                }

                // Tải lại danh sách liên kết kèm theo bảng SAN_PHAM để View vẽ lại Grid
                db.Entry(cT_KHUYEN_MAI).Collection(x => x.CTKM_SAN_PHAM).Load();
            }
            catch
            {
                cT_KHUYEN_MAI.CTKM_SAN_PHAM = new List<CTKM_SAN_PHAM>();
            }
            var dsBienTheReload = (from bt in db.BIEN_THE_SP
                                   join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                                   select new
                                   {
                                       Ma_Doi_Tuong = bt.Ma_Bien_The,
                                       Ten_Hien_Thi = sp.Ten_San_Pham + " - " + (bt.MAU_SAC.Ten_Mau ?? "") + " " + (bt.DUNGLUONG.Dung_Luong ?? "")
                                   }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsBienThe = new SelectList(dsBienTheReload, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            var dsComboReload = db.COMBO
                                  .Select(cb => new
                                  {
                                      Ma_Doi_Tuong = cb.Ma_Com_Bo,
                                      Ten_Hien_Thi = "[COMBO] " + cb.Ten_Com_Bo
                                  }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsCombo = new SelectList(dsComboReload, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            return View(cT_KHUYEN_MAI);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(string id)
        {
            CT_KHUYEN_MAI cTKM = db.CT_KHUYEN_MAI.Find(id);
            try
            {
                db.CT_KHUYEN_MAI.Remove(cTKM);
                db.SaveChanges();
                TempData["SuccessMessage"] = "Xóa chương trình khuyến mãi thành công!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xóa chương trình khuyến mãi: " + ex.Message;
                return RedirectToAction("Index");
            }
        }
        #region Helper Methods

        private void PopulateDropdowns()
        {
            var dsBienThe = (from bt in db.BIEN_THE_SP
                             join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                             select new
                             {
                                 Ma_Doi_Tuong = bt.Ma_Bien_The,
                                 Ten_Hien_Thi = sp.Ten_San_Pham + " - " + (bt.MAU_SAC != null ? bt.MAU_SAC.Ten_Mau : "") + " " + (bt.DUNGLUONG != null ? bt.DUNGLUONG.Dung_Luong : "") + " (" + bt.Ma_Bien_The + ")"
                             }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsBienThe = new SelectList(dsBienThe, "Ma_Doi_Tuong", "Ten_Hien_Thi");

            var dsCombo = db.COMBO
                            .Select(cb => new
                            {
                                Ma_Doi_Tuong = cb.Ma_Com_Bo,
                                Ten_Hien_Thi = "[COMBO] " + cb.Ten_Com_Bo
                            }).OrderBy(x => x.Ten_Hien_Thi).ToList();

            ViewBag.DsCombo = new SelectList(dsCombo, "Ma_Doi_Tuong", "Ten_Hien_Thi");
        }

        private bool checkTime(DateTime ngayBatDau, DateTime ngayKetThuc)
        {
            return ngayBatDau < ngayKetThuc;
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
