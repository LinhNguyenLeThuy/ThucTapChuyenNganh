using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TMDT.Models;

namespace TMDT.Controllers
{
    public class NQ_MENUController : AdminBaseController
    {
        private WebTMDTEntities1 db = new WebTMDTEntities1();

        // 1. THÀNH PHẦN NHÓM QUYỀN
        [ChildActionOnly]
        public ActionResult _NhomQuyenModal()
        {
            string lastMaNQ = db.NHOM_QUYEN
                                .OrderByDescending(x => x.Ma_Nhom_Quyen)
                                .Select(x => x.Ma_Nhom_Quyen)
                                .FirstOrDefault();

            string nextMaNQ = AutoGenerateKey.CreateNextCode(lastMaNQ, "NQ", 6);

            NHOM_QUYEN model = new NHOM_QUYEN();
            model.Ma_Nhom_Quyen = nextMaNQ;

            return PartialView(model);
        }

        [HttpPost]
        public JsonResult NhomQuyen(NHOM_QUYEN model)
        {
            try
            {
                if (db.NHOM_QUYEN.Any(x => x.Ma_Nhom_Quyen == model.Ma_Nhom_Quyen))
                {
                    // Nếu không may bị trùng (do người khác vừa tạo nhanh trước), tự động cấp mã mới luôn
                    string lastMaNQ = db.NHOM_QUYEN.OrderByDescending(x => x.Ma_Nhom_Quyen).Select(x => x.Ma_Nhom_Quyen).FirstOrDefault();
                    model.Ma_Nhom_Quyen = AutoGenerateKey.CreateNextCode(lastMaNQ, "NQ", 6);
                }

                if (string.IsNullOrEmpty(model.Ten_Nhom_Quyen))
                    return Json(new { success = false, message = "Vui lòng nhập Tên nhóm quyền!" });

                if (db.NHOM_QUYEN.Any(x => x.Ten_Nhom_Quyen == model.Ten_Nhom_Quyen))
                    return Json(new { success = false, message = "Tên nhóm quyền này đã tồn tại!" });

                db.NHOM_QUYEN.Add(model);
                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    data = new { id = model.Ma_Nhom_Quyen, name = model.Ten_Nhom_Quyen, desc = model.Mo_Ta }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        [HttpPost]
        public JsonResult UpdateNhomQuyen(NHOM_QUYEN model)
        {
            try
            {
                if (string.IsNullOrEmpty(model.Ten_Nhom_Quyen))
                    return Json(new { success = false, message = "Tên nhóm quyền không được để trống!" });

                var nq = db.NHOM_QUYEN.Find(model.Ma_Nhom_Quyen);
                if (nq == null) return Json(new { success = false, message = "Không tìm thấy nhóm quyền!" });

                // Kiểm tra trùng tên với nhóm khác
                if (db.NHOM_QUYEN.Any(x => x.Ten_Nhom_Quyen == model.Ten_Nhom_Quyen && x.Ma_Nhom_Quyen != model.Ma_Nhom_Quyen))
                    return Json(new { success = false, message = "Tên nhóm quyền này đã tồn tại!" });

                nq.Ten_Nhom_Quyen = model.Ten_Nhom_Quyen.Trim();
                nq.Mo_Ta = model.Mo_Ta?.Trim();
                db.SaveChanges();

                return Json(new { success = true, data = new { id = nq.Ma_Nhom_Quyen, name = nq.Ten_Nhom_Quyen, desc = nq.Mo_Ta } });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
        }

        [HttpPost]
        public JsonResult DeleteNhomQuyen(string id)
        {
            try
            {
                var nq = db.NHOM_QUYEN.Find(id);
                if (nq == null) return Json(new { success = false, message = "Không tìm thấy nhóm quyền!" });

                // Lưu ý: Cần xóa liên kết trong bảng trung gian trước nếu DB không để Cascade Delete
                nq.CHUC_NANG.Clear();

                db.NHOM_QUYEN.Remove(nq);
                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Không thể xóa! Nhóm quyền này có thể đang được gắn với tài khoản người dùng hoặc dữ liệu khác." }); }
        }

        [ChildActionOnly]
        public ActionResult _MenuModal()
        {
            string lastMaMenu = db.MENU
                                  .OrderByDescending(x => x.Ma_Menu)
                                  .Select(x => x.Ma_Menu)
                                  .FirstOrDefault();

            string nextMaMenu = AutoGenerateKey.CreateNextCode(lastMaMenu, "MN", 7);

            MENU model = new MENU();
            model.Ma_Menu = nextMaMenu;

            return PartialView(model);
        }

        [HttpPost]
        public JsonResult Menu(MENU model)
        {
            try
            {
                if (db.MENU.Any(x => x.Ma_Menu == model.Ma_Menu))
                {
                    string lastMaMenu = db.MENU.OrderByDescending(x => x.Ma_Menu).Select(x => x.Ma_Menu).FirstOrDefault();
                    model.Ma_Menu = AutoGenerateKey.CreateNextCode(lastMaMenu, "MN", 7);
                }

                if (string.IsNullOrEmpty(model.Ten_Menu) || string.IsNullOrEmpty(model.Duong_Dan_URL))
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ các trường bắt buộc của Menu!" });

                if (db.MENU.Any(x => x.Ten_Menu == model.Ten_Menu))
                    return Json(new { success = false, message = "Tên hiển thị menu này đã tồn tại!" });

                db.MENU.Add(model);
                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    data = new { id = model.Ma_Menu, name = model.Ten_Menu, url = model.Duong_Dan_URL }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
        [HttpPost]
        public JsonResult UpdateMenu(MENU model)
        {
            try
            {
                if (string.IsNullOrEmpty(model.Ten_Menu) || string.IsNullOrEmpty(model.Duong_Dan_URL))
                    return Json(new { success = false, message = "Vui lòng điền đầy đủ thông tin!" });

                var menu = db.MENU.Find(model.Ma_Menu);
                if (menu == null) return Json(new { success = false, message = "Không tìm thấy menu!" });

                if (db.MENU.Any(x => x.Ten_Menu == model.Ten_Menu && x.Ma_Menu != model.Ma_Menu))
                    return Json(new { success = false, message = "Tên hiển thị menu này đã tồn tại!" });

                menu.Ten_Menu = model.Ten_Menu.Trim();
                menu.Duong_Dan_URL = model.Duong_Dan_URL.Trim();
                db.SaveChanges();

                return Json(new { success = true, data = new { id = menu.Ma_Menu, name = menu.Ten_Menu, url = menu.Duong_Dan_URL } });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Lỗi: " + ex.Message }); }
        }

        [HttpPost]
        public JsonResult DeleteMenu(string id)
        {
            try
            {
                var menu = db.MENU.Find(id);
                if (menu == null) return Json(new { success = false, message = "Không tìm thấy menu!" });

                menu.CHUC_NANG.Clear(); // Xóa liên kết bảng trung gian với Chức Năng

                db.MENU.Remove(menu);
                db.SaveChanges();
                return Json(new { success = true });
            }
            catch (Exception ex) { return Json(new { success = false, message = "Lỗi hệ thống khi xóa menu: " + ex.Message }); }
        }
    }
}