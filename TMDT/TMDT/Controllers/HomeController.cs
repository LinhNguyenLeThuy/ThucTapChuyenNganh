using Microsoft.AspNet.Identity;
using Microsoft.Owin.Security;
using PagedList;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;
using TMDT.Models; // Thay thế bằng namespace thực tế của bạn
public class HomeController : Controller
{
    private WebTMDTEntities1 db = new WebTMDTEntities1();

    // 1. CẬP NHẬT TRONG ACTION INDEX (Phần xử lý Combo)
    public ActionResult Index(string searchString, string maHang, string maDanhMuc, string maMau, string maDungLuong, decimal? giaTu, decimal? giaDen, string sapXep, int? page)
    {
        DateTime ngayHienTai = DateTime.Now;
        int pageSize = 20;
        int pageNumber = (page ?? 1);

        var listKhuyenMai = GetActiveKhuyenMais(ngayHienTai);
        var listDanhMuc = db.DANH_MUC.ToList();
        ViewBag.Hangs = db.HANG_SAN_XUAT.ToList();
        ViewBag.MauSacs = db.MAU_SAC.ToList();
        ViewBag.DungLuongs = db.DUNGLUONG.ToList();

        // 2. NẠP DANH SÁCH GÓI COMBO
        var listCombosInDb = db.COMBO.Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
                                     .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
                                     .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
                                     .ToList();

        // Lấy trước tất cả KM Combo active để tránh N+1 Query
        var activeKmCombos = (from ctksp in db.CTKM_SAN_PHAM
                              join ctkm in db.CT_KHUYEN_MAI on ctksp.Ma_CTKM equals ctkm.Ma_CTKM
                              where ctksp.Loai_Doi_Tuong.Trim().ToUpper() == "COMBO"
                                 && ctkm.Ngay_Bat_Dau_CT <= ngayHienTai
                                 && ctkm.Ngay_Ket_Thuc_CT >= ngayHienTai
                              select ctksp).ToList();

        var listComboHienThi = new List<ComboKhuyenMaiItem>();

        foreach (var cb in listCombosInDb)
        {
            var kmItem = activeKmCombos.FirstOrDefault(x => x.Ma_Doi_Tuong.Trim() == cb.Ma_Com_Bo.Trim());

            decimal giaGoc = cb.Gia_Ban;
            decimal mucGiam = kmItem?.Muc_Giam_Gia ?? 0;
            string donVi = (kmItem?.Don_Vi ?? "%").Trim();
            decimal giaKM = giaGoc;

            if (kmItem != null && mucGiam > 0)
            {
                if (donVi == "%")
                {
                    giaKM = giaGoc - (giaGoc * (mucGiam / 100m));
                }
                else // "VND", "Đồng", "d", ...
                {
                    giaKM = Math.Max(0, giaGoc - mucGiam);
                }
            }

            var danhSachThanhPhan = cb.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
            {
                TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau == "None"?"": ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau) + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong == "None" ? "" : ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong)).Trim(),
                SoLuong = ct.So_Luong
            }).ToList();

            listComboHienThi.Add(new ComboKhuyenMaiItem
            {
                Ma_Com_Bo = cb.Ma_Com_Bo,
                Ten_Com_Bo = cb.Ten_Com_Bo,
                Ma_Danh_Muc = cb.Ma_Danh_Muc,
                Hinh_Anh = string.IsNullOrEmpty(cb.Hinh_Anh) ? "no-image.jpg" : cb.Hinh_Anh,
                Gia_Goc_Combo = giaGoc,
                Gia_Khuyen_Mai = giaKM,
                Muc_Giam = (double)mucGiam,
                Don_Vi = donVi,
                DanhSachThanhPhan = danhSachThanhPhan
            });
        }

        ViewBag.DanhSachComboTrangChu = listComboHienThi;

        // 3. Filter & Pagination Sản phẩm lẻ
        var query = BuildProductQuery();
        query = ApplyFilters(query, searchString, maHang, maDanhMuc, maMau, maDungLuong, giaTu, giaDen);
        query = ApplySorting(query, sapXep);

        var pagedSanPhams = query.ToPagedList(pageNumber, pageSize);
        var pagedHTList = MapToSanPhamHienThi(pagedSanPhams, ngayHienTai);

        var viewModel = new HomeViewModel
        {
            KhuyenMais = listKhuyenMai,
            DanhMucs = listDanhMuc,
            SanPhams = pagedHTList
        };

        return View(viewModel);
    }


    // Chức năng Tra cứu lộ trình đơn hàng nhanh bằng SĐT cho khách vãng lai
    public ActionResult TrackOrder(string sdt)
    {
        if (string.IsNullOrEmpty(sdt))
        {
            return RedirectToAction("Index");
        }

        sdt = sdt.Trim();

        // 1. Query lấy danh sách đơn hàng
        var donHangs = db.DON_HANG
                         .Include(d => d.TRANG_THAI_DH)
                         .Include(d => d.PHUONG_THUC_TT)
                         .Include(d => d.CHI_TIET_DON_HANG)
                         .Include(d => d.CHI_TIET_COMBO_DONHANG)
                         .Include(d => d.LICH_SU_DON_HANG.Select(l => l.TRANG_THAI_DH))
                         .Where(d => d.SDT_Nhan == sdt)
                         .OrderByDescending(d => d.Ngay_Dat)
                         .ToList();

        // 2. Tra cứu danh sách Biến thể lẻ
        var listMaBienTheLe = donHangs
            .SelectMany(d => d.CHI_TIET_DON_HANG)
            .Where(ct => ct.Loai_Doi_Tuong == "BIEN_THE")
            .Select(ct => ct.Ma_Doi_Tuong)
            .Distinct()
            .ToList();

        var dictBienThe = db.BIEN_THE_SP
            .Include(b => b.SAN_PHAM)
            .Include(b => b.SAN_PHAM.HINH_ANH)
            .Include(b => b.MAU_SAC)
            .Include(b => b.DUNGLUONG)
            .Where(b => listMaBienTheLe.Contains(b.Ma_Bien_The))
            .ToDictionary(b => b.Ma_Bien_The, b => b);

        // 3. Tra cứu danh sách Combo
        var listMaCombo = donHangs
            .SelectMany(d => d.CHI_TIET_DON_HANG)
            .Where(ct => ct.Loai_Doi_Tuong == "COMBO")
            .Select(ct => ct.Ma_Doi_Tuong)
            .Distinct()
            .ToList();

        var dictCombo = db.COMBO
            .Where(c => listMaCombo.Contains(c.Ma_Com_Bo))
            .ToDictionary(c => c.Ma_Com_Bo, c => c);

        ViewBag.DictBienThe = dictBienThe;
        ViewBag.DictCombo = dictCombo;
        ViewBag.SDT = sdt;

        return View(donHangs);
    }

    // GET: /Home/Detail
    public ActionResult Detail(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return RedirectToAction("Index");
        }

        DateTime ngayHienTai = DateTime.Now;
        //id là combo
        var comboInDb = db.COMBO
            .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
            .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
            .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
            .FirstOrDefault(c => c.Ma_Com_Bo == id);

        if (comboInDb != null)
        {
            // 1. Tìm chương trình khuyến mãi áp dụng trực tiếp cho Combo này
            var kmCombo = (from ctksp in db.CTKM_SAN_PHAM
                           join ctkm in db.CT_KHUYEN_MAI on ctksp.Ma_CTKM equals ctkm.Ma_CTKM
                           where ctksp.Ma_Doi_Tuong == comboInDb.Ma_Com_Bo
                              && ctksp.Loai_Doi_Tuong == "COMBO"
                              && ctkm.Ngay_Bat_Dau_CT <= ngayHienTai
                              && ctkm.Ngay_Ket_Thuc_CT >= ngayHienTai
                           select ctksp).FirstOrDefault();

            decimal giaGocCombo = comboInDb.Gia_Ban;
            decimal giaBanThucTeCombo = giaGocCombo;
            string nhanKhuyenMaiCombo = "";
            decimal mucGiamCombo = 0;
            string donViCombo = "%";

            if (kmCombo != null && giaGocCombo > 0)
            {
                mucGiamCombo = kmCombo.Muc_Giam_Gia;
                donViCombo = kmCombo.Don_Vi;

                if (donViCombo == "%")
                {
                    giaBanThucTeCombo = giaGocCombo - (giaGocCombo * (mucGiamCombo / 100m));
                    nhanKhuyenMaiCombo = $"-{mucGiamCombo:0}%";
                }
                else if (donViCombo == "VND" || donViCombo == "Đồng")
                {
                    giaBanThucTeCombo = Math.Max(0, giaGocCombo - mucGiamCombo);
                    nhanKhuyenMaiCombo = "Khuyến mãi";
                }
            }

            // 2. Bóc tách danh sách các sản phẩm/biến thể thành phần cấu thành Combo
            var danhSachThanhPhanCombo = comboInDb.CHI_TIET_COMBO.Select(ct => {
                var bt = ct.BIEN_THE_SP;
                var sanpham = bt?.SAN_PHAM;

                // Lấy ảnh đại diện của sản phẩm gốc (hoặc ảnh riêng của sp)
                string img = sanpham?.HINH_ANH?.FirstOrDefault()?.Duong_Dan_HA ?? "Products/default.png";
                string tenMau = bt?.MAU_SAC?.Ten_Mau == "None" ? "": bt?.MAU_SAC?.Ten_Mau;
                string dungLuong = bt?.DUNGLUONG?.Dung_Luong == "None" ? "" : bt?.DUNGLUONG?.Dung_Luong ;
                string tenBienThe = (tenMau + " " + dungLuong).Trim();

                return new ComboThanhPhanItem
                {
                    MaSanPham = sanpham?.Ma_San_Pham,
                    TenSanPham = sanpham?.Ten_San_Pham ?? ct.Ma_Bien_The,
                    TenBienThe =  tenBienThe,
                    HinhAnh = img,
                    GiaGoc = bt?.Gia_Goc ?? 0,
                    SoLuong = ct.So_Luong
                };
            }).ToList();

            // 3. Đóng gói ViewModel dành riêng cho Combo
            var comboViewModel = new SanPhamChiTietViewModel
            {
                IsCombo = true, // Cần bổ sung bool IsCombo { get; set; } trong SanPhamChiTietViewModel nếu chưa có
                ComboDetail = new ComboKhuyenMaiItem
                {
                    Ma_Com_Bo = comboInDb.Ma_Com_Bo,
                    Ten_Com_Bo = comboInDb.Ten_Com_Bo,
                    Ma_Danh_Muc = comboInDb.Ma_Danh_Muc,
                    Hinh_Anh = string.IsNullOrEmpty(comboInDb.Hinh_Anh) ? "no-image.jpg" : comboInDb.Hinh_Anh,
                    Mo_Ta = comboInDb.Mo_Ta,
                    Gia_Goc_Combo = giaGocCombo,
                    Gia_Khuyen_Mai = giaBanThucTeCombo,
                    Muc_Giam = (double)mucGiamCombo,
                    Don_Vi = donViCombo,
                    DanhSachThanhPhan = danhSachThanhPhanCombo
                },
                GiaGocMacDinh = giaGocCombo,
                GiaBanThucTeMacDinh = giaBanThucTeCombo,
                NhanKhuyenMai = nhanKhuyenMaiCombo,
                MucGiamGia = mucGiamCombo,
                DonViKhuyenMai = donViCombo
            };

            return View(comboViewModel);
        }
        //id là mã sản phẩm
        var sp = db.SAN_PHAM
            .Include(s => s.HANG_SAN_XUAT)
            .Include(s => s.DANH_MUC)
            .Include(s => s.HINH_ANH)
            .Include(s => s.BIEN_THE_SP)
            .Include(s => s.BIEN_THE_SP.Select(b => b.MAU_SAC))
            .Include(s => s.BIEN_THE_SP.Select(b => b.DUNGLUONG))
            .FirstOrDefault(s => s.Ma_San_Pham == id);

        if (sp == null)
        {
            return HttpNotFound();
        }

        // Lấy tất cả chương trình khuyến mãi active của các BIẾN THỂ thuộc sản phẩm này
        var listMaBT = sp.BIEN_THE_SP.Select(b => b.Ma_Bien_The).ToList();
        var activeKmDict = (from kmSp in db.CTKM_SAN_PHAM
                            join km in db.CT_KHUYEN_MAI on kmSp.Ma_CTKM equals km.Ma_CTKM
                            where listMaBT.Contains(kmSp.Ma_Doi_Tuong)
                               && kmSp.Loai_Doi_Tuong == "BIEN_THE"
                               && km.Ngay_Bat_Dau_CT <= ngayHienTai
                               && km.Ngay_Ket_Thuc_CT >= ngayHienTai
                            select kmSp).ToDictionary(k => k.Ma_Doi_Tuong, v => v);

        var dictionaryKmBienThe = new Dictionary<string, BienTheKM>();
        foreach (var bt in sp.BIEN_THE_SP)
        {
            if (activeKmDict.ContainsKey(bt.Ma_Bien_The))
            {
                var km = activeKmDict[bt.Ma_Bien_The];
                dictionaryKmBienThe[bt.Ma_Bien_The] = new BienTheKM
                {
                    MucGiam = km.Muc_Giam_Gia,
                    DonVi = km.Don_Vi
                };
            }
            else
            {
                dictionaryKmBienThe[bt.Ma_Bien_The] = new BienTheKM
                {
                    MucGiam = 0m,
                    DonVi = "%"
                };
            }
        }
        ViewBag.DictionaryKmBienThe = dictionaryKmBienThe;

        // Chọn biến thể đầu tiên làm mặc định
        var bienTheMacDinh = sp.BIEN_THE_SP.FirstOrDefault();
        decimal giaGoc = bienTheMacDinh != null ? bienTheMacDinh.Gia_Goc : 0;
        decimal giaBanThucTe = giaGoc;
        string nhanKhuyenMai = "";
        decimal mucGiamMacDinh = 0;
        string donViMacDinh = "%";

        if (bienTheMacDinh != null && activeKmDict.ContainsKey(bienTheMacDinh.Ma_Bien_The))
        {
            var kmDefault = activeKmDict[bienTheMacDinh.Ma_Bien_The];
            mucGiamMacDinh = kmDefault.Muc_Giam_Gia;
            donViMacDinh = kmDefault.Don_Vi;

            if (donViMacDinh == "%")
            {
                giaBanThucTe = giaGoc - (giaGoc * (mucGiamMacDinh / 100m));
                nhanKhuyenMai = $"-{mucGiamMacDinh:0}%";
            }
            else if (donViMacDinh == "VND" || donViMacDinh == "Đồng")
            {
                giaBanThucTe = Math.Max(0, giaGoc - mucGiamMacDinh);
                nhanKhuyenMai = "Khuyến mãi";
            }
        }

        // Lấy 4 sản phẩm liên quan
        var listLienQuan = db.SAN_PHAM
            .Include(s => s.HANG_SAN_XUAT)
            .Include(s => s.HINH_ANH)
            .Include(s => s.BIEN_THE_SP)
            .Where(s => s.Ma_Hang_SX == sp.Ma_Hang_SX && s.Ma_San_Pham != sp.Ma_San_Pham)
            .Take(4)
            .ToList();

        var pagedListLienQuan = new StaticPagedList<SAN_PHAM>(listLienQuan, 1, Math.Max(1, listLienQuan.Count), listLienQuan.Count);
        var spLienQuanHienThi = MapToSanPhamHienThi(pagedListLienQuan, ngayHienTai).ToList();

        var viewModel = new SanPhamChiTietViewModel
        {
            IsCombo = false,
            SanPham = sp,
            DanhSachHinhAnh = sp.HINH_ANH.ToList(),
            DanhSachBienThe = sp.BIEN_THE_SP.ToList(),
            BienTheMacDinh = bienTheMacDinh,
            GiaGocMacDinh = giaGoc,
            GiaBanThucTeMacDinh = giaBanThucTe,
            NhanKhuyenMai = nhanKhuyenMai,
            MucGiamGia = mucGiamMacDinh,
            DonViKhuyenMai = donViMacDinh,
            SanPhamLienQuan = spLienQuanHienThi
        };

        return View(viewModel);
    }
    public ActionResult ChiTietKM(string id, int? page)
    {
        if (string.IsNullOrEmpty(id))
        {
            return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
        }

        DateTime ngayHienTai = DateTime.Now;

        // 1. Query lấy chi tiết khuyến mãi
        var ctkm = db.CT_KHUYEN_MAI.FirstOrDefault(x => x.Ma_CTKM == id);
        if (ctkm == null)
        {
            return HttpNotFound();
        }

        // 2. Lấy danh sách Sản phẩm (Biến thể) thuộc CTKM
        var listMaBT = db.CTKM_SAN_PHAM
             .Where(x => x.Ma_CTKM == id && x.Loai_Doi_Tuong == "BIEN_THE")
             .Select(x => x.Ma_Doi_Tuong)
             .ToList();

        var listSanPham = (from bt in db.BIEN_THE_SP
                           join sp in db.SAN_PHAM on bt.Ma_San_Pham equals sp.Ma_San_Pham
                           where listMaBT.Contains(bt.Ma_Bien_The)
                           select sp)
                           .Distinct()
                           .Include(s => s.HANG_SAN_XUAT)
                           .Include(s => s.HINH_ANH)
                           .Include(s => s.BIEN_THE_SP)
                           .ToList();

        var pagedListSP = new StaticPagedList<SAN_PHAM>(listSanPham, 1, Math.Max(1, listSanPham.Count), listSanPham.Count);
        var listSanPhamHienThi = MapToSanPhamHienThi(pagedListSP, ngayHienTai).ToList();

        // 3. Lấy danh sách Gói Combo thuộc CTKM
        var listKmCombo = db.CTKM_SAN_PHAM
            .Where(x => x.Ma_CTKM == id && x.Loai_Doi_Tuong == "COMBO")
            .ToList();

        var listMaCB = listKmCombo.Select(x => x.Ma_Doi_Tuong).ToList();

        var listCombosInDb = db.COMBO
            .Include("CHI_TIET_COMBO.BIEN_THE_SP.SAN_PHAM")
            .Include("CHI_TIET_COMBO.BIEN_THE_SP.MAU_SAC")
            .Include("CHI_TIET_COMBO.BIEN_THE_SP.DUNGLUONG")
            .Where(cb => listMaCB.Contains(cb.Ma_Com_Bo))
            .ToList();

        var listComboHienThi = new List<ComboKhuyenMaiItem>();

        foreach (var cb in listCombosInDb)
        {
            var kmItem = listKmCombo.FirstOrDefault(x => x.Ma_Doi_Tuong == cb.Ma_Com_Bo);
            decimal giaGoc = cb.Gia_Ban;
            double mucGiam = (double)(kmItem?.Muc_Giam_Gia ?? 0);
            string donVi = kmItem?.Don_Vi ?? "%";
            decimal giaKM = giaGoc;

            if (donVi == "%")
            {
                giaKM = giaGoc - (giaGoc * (decimal)(mucGiam / 100));
            }
            else if (donVi == "VND" || donVi == "Đồng")
            {
                giaKM = Math.Max(0, giaGoc - (decimal)mucGiam);
            }

            var danhSachThanhPhan = cb.CHI_TIET_COMBO.Select(ct => new ComboThanhPhanItem
            {
                TenSanPham = ct.BIEN_THE_SP?.SAN_PHAM?.Ten_San_Pham ?? ct.Ma_Bien_The,
                TenBienThe = ((ct.BIEN_THE_SP?.MAU_SAC?.Ten_Mau ?? "") + " " + (ct.BIEN_THE_SP?.DUNGLUONG?.Dung_Luong ?? "")).Trim(),
                SoLuong = ct.So_Luong
            }).ToList();

            listComboHienThi.Add(new ComboKhuyenMaiItem
            {
                Ma_Com_Bo = cb.Ma_Com_Bo,
                Ten_Com_Bo = cb.Ten_Com_Bo,
                Hinh_Anh = string.IsNullOrEmpty(cb.Hinh_Anh) ? "no-image.jpg" : cb.Hinh_Anh,
                Gia_Goc_Combo = giaGoc,
                Gia_Khuyen_Mai = giaKM,
                Muc_Giam = mucGiam,
                Don_Vi = donVi,
                DanhSachThanhPhan = danhSachThanhPhan
            });
        }

        ViewBag.DanhSachCombo = listComboHienThi;

        // 4. Map thông tin chung sang ViewModel
        var viewModel = new CTKM
        {
            MaCTKM = ctkm.Ma_CTKM,
            TenCTKM = ctkm.Ten_CTKM,
            NoiDung = ctkm.Noi_Dung_CT,
            DieuKhoan = ctkm.Dieu_Khoan,
            AnhBanner = ctkm.Anh_Banner,
            NgayBD = ctkm.Ngay_Bat_Dau_CT,
            NgayKT = ctkm.Ngay_Ket_Thuc_CT,
            SanPhamKhuyenMai = listSanPhamHienThi
        };

        return View(viewModel);
    }

    #region Hàm con bổ trợ (Helper Methods)

    // Hàm 1: Lấy danh sách chương trình khuyến mãi đang hoạt động
    private List<CT_KHUYEN_MAI> GetActiveKhuyenMais(DateTime ngayHienTai)
    {
        return db.CT_KHUYEN_MAI
            .Where(k => k.Ngay_Bat_Dau_CT <= ngayHienTai && k.Ngay_Ket_Thuc_CT >= ngayHienTai)
            .ToList();
    }

    // Hàm 2: Khởi tạo query gốc kèm theo các liên kết thực thể cần thiết (Eager Loading)
    private IQueryable<SAN_PHAM> BuildProductQuery()
    {
        return db.SAN_PHAM
            .Include(s => s.HANG_SAN_XUAT)
            .Include(s => s.HINH_ANH)
            .Include(s => s.BIEN_THE_SP)
            .AsQueryable();
    }

    // Hàm 3: Áp dụng các điều kiện lọc sản phẩm và gán giá trị cho ViewBag
    private IQueryable<SAN_PHAM> ApplyFilters(IQueryable<SAN_PHAM> query, string searchString, string maHang, string maDanhMuc, string maMau, string maDungLuong, decimal? giaTu, decimal? giaDen)
    {
        // Lọc theo tên
        if (!string.IsNullOrEmpty(searchString))
        {
            searchString = searchString.Trim();
            query = query.Where(s => s.Ten_San_Pham.Contains(searchString));
            ViewBag.CurrentSearch = searchString;
        }
        // Lọc theo danh mục
        if (!string.IsNullOrEmpty(maDanhMuc))
        {
            query = query.Where(s => s.Ma_Danh_Muc == maDanhMuc);
            ViewBag.SelectedDanhMuc = maDanhMuc;
        }
        // Lọc theo hãng sx
        if (!string.IsNullOrEmpty(maHang))
        {
            query = query.Where(s => s.Ma_Hang_SX == maHang);
            ViewBag.SelectedHang = maHang;
        }
        // Lọc theo Màu sắc (Kiểm tra trong danh sách biến thể của sản phẩm)
        if (!string.IsNullOrEmpty(maMau))
        {
            query = query.Where(s => s.BIEN_THE_SP.Any(b => b.Ma_Mau == maMau));
            ViewBag.SelectedMau = maMau;
        }

        // Lọc theo Dung lượng (Kiểm tra trong danh sách biến thể của sản phẩm)
        if (!string.IsNullOrEmpty(maDungLuong))
        {
            query = query.Where(s => s.BIEN_THE_SP.Any(b => b.Ma_Dung_Luong == maDungLuong));
            ViewBag.SelectedDungLuong = maDungLuong;
        }
        // Lọc theo khoảng giá (từ...đến)
        if (giaTu.HasValue)
        {
            query = query.Where(s => s.BIEN_THE_SP.Any(b => b.Gia_Goc >= giaTu.Value));
            ViewBag.GiaTu = giaTu;
        }
        if (giaDen.HasValue)
        {
            query = query.Where(s => s.BIEN_THE_SP.Any(b => b.Gia_Goc <= giaDen.Value));
            ViewBag.GiaDen = giaDen;
        }

        return query;
    }

    // Hàm 4: Áp dụng sắp xếp theo giá hoặc mã sản phẩm
    private IQueryable<SAN_PHAM> ApplySorting(IQueryable<SAN_PHAM> query, string sapXep)
    {
        if (sapXep == "gia-tang")
        {
            query = query.OrderBy(s => s.BIEN_THE_SP.FirstOrDefault().Gia_Goc);
            ViewBag.SapXep = sapXep;
        }
        else if (sapXep == "gia-giam")
        {
            query = query.OrderByDescending(s => s.BIEN_THE_SP.FirstOrDefault().Gia_Goc);
            ViewBag.SapXep = sapXep;
        }
        else
        {
            query = query.OrderBy(s => s.Ma_San_Pham);
        }

        return query;
    }

    // Hàm 5: Ánh xạ danh sách phân trang gốc sang danh sách phân trang hiển thị kèm tính toán khuyến mãi
    private StaticPagedList<SanPhamHienThi> MapToSanPhamHienThi(IPagedList<SAN_PHAM> pagedSanPhams, DateTime ngayHienTai)
    {
        var listMaBienThe = pagedSanPhams.SelectMany(s => s.BIEN_THE_SP.Select(b => b.Ma_Bien_The)).ToList();

        // Lấy tất cả CTKM active áp dụng cho các Biến thể trong trang này
        var activeKmDict = (from kmSp in db.CTKM_SAN_PHAM
                            join km in db.CT_KHUYEN_MAI on kmSp.Ma_CTKM equals km.Ma_CTKM
                            where listMaBienThe.Contains(kmSp.Ma_Doi_Tuong)
                               && kmSp.Loai_Doi_Tuong == "BIEN_THE"
                               && km.Ngay_Bat_Dau_CT <= ngayHienTai
                               && km.Ngay_Ket_Thuc_CT >= ngayHienTai
                            select kmSp).ToDictionary(k => k.Ma_Doi_Tuong, v => v);

        var htSanPhams = pagedSanPhams.Select(sp =>
        {
            BIEN_THE_SP bienTheThapNhat = null;
            decimal giaGocThapNhat = 0;
            decimal giaThucTeThapNhat = decimal.MaxValue;
            string nhanKhuyenMaiThapNhat = "";

            if (sp.BIEN_THE_SP != null && sp.BIEN_THE_SP.Any())
            {
                // Duyệt qua TẤT CẢ biến thể của sản phẩm để tìm biến thể có GIÁ THỰC TẾ THẤP NHẤT
                foreach (var bt in sp.BIEN_THE_SP)
                {
                    decimal gGoc = bt.Gia_Goc;
                    decimal gThucTe = gGoc;
                    string nhanKM = "";

                    if (activeKmDict.ContainsKey(bt.Ma_Bien_The) && gGoc > 0)
                    {
                        var km = activeKmDict[bt.Ma_Bien_The];
                        if (km.Don_Vi == "%")
                        {
                            gThucTe = gGoc - (gGoc * (km.Muc_Giam_Gia / 100m));
                            nhanKM = $"-{km.Muc_Giam_Gia:0}%";
                        }
                        else if (km.Don_Vi == "VND" || km.Don_Vi == "Đồng")
                        {
                            gThucTe = Math.Max(0, gGoc - km.Muc_Giam_Gia);
                            nhanKM = "Khuyến mãi";
                        }
                    }

                    // Nếu tìm thấy biến thể có giá sau KM thấp hơn thì ghi nhận
                    if (gThucTe < giaThucTeThapNhat)
                    {
                        giaThucTeThapNhat = gThucTe;
                        giaGocThapNhat = gGoc;
                        nhanKhuyenMaiThapNhat = nhanKM;
                        bienTheThapNhat = bt;
                    }
                }
            }

            // Trường hợp không có biến thể nào
            if (giaThucTeThapNhat == decimal.MaxValue)
            {
                giaThucTeThapNhat = 0;
            }

            return new SanPhamHienThi
            {
                Ma_San_Pham = sp.Ma_San_Pham,
                Ma_Danh_Muc =sp.Ma_Danh_Muc,
                Ten_San_Pham = sp.Ten_San_Pham,
                Ten_Hang_SX = sp.HANG_SAN_XUAT?.Ten_Hang_SX ?? "---",
                Anh_Dai_Dien = sp.HINH_ANH.FirstOrDefault()?.Duong_Dan_HA,
                Mo_Ta = sp.Mo_Ta,
                Gia_Goc = giaGocThapNhat,
                Gia_Ban_Thuc_Te = giaThucTeThapNhat,
                Nhan_Khuyen_Mai = nhanKhuyenMaiThapNhat,
                So_Luong_Kho = bienTheThapNhat != null ? bienTheThapNhat.So_Luong_Kho : 0
            };
        }).ToList();

        return new StaticPagedList<SanPhamHienThi>(htSanPhams, pagedSanPhams);
    }

    #endregion
    [HttpGet]
    public ActionResult SoSanh(string id1, string id2)
    {
        if (string.IsNullOrEmpty(id1) && !string.IsNullOrEmpty(id2))
        {
            return RedirectToAction("Index");
        }

        var viewModel = new SoSanhViewModel();
        if (!string.IsNullOrEmpty(id1))
        {
            viewModel.SanPham1 = GetSingleSanPhamHienThi(id1, DateTime.Now);


            if (viewModel.SanPham1 != null)
            {
                viewModel.ThongSoKyThuat1 = db.CHI_TIET_THONG_SO
                    .Where(t => t.Ma_San_Pham == id1)
                    .ToList();
            }
        }

        if (!string.IsNullOrEmpty(id2))
        {
            viewModel.SanPham2 = GetSingleSanPhamHienThi(id2, DateTime.Now);
            if (viewModel.SanPham2 != null)
            {
                viewModel.ThongSoKyThuat2 = db.CHI_TIET_THONG_SO
                    .Where(t => t.Ma_San_Pham == id2)
                    .ToList();
            }

        }
        // Nếu truyền ID nhưng không tìm thấy sản phẩm nào trong DB
        if (viewModel.SanPham1 == null && viewModel.SanPham2 == null)
        {
            return RedirectToAction("Index");
        }

        ViewBag.Title = "So Sánh Cấu Hình Sản Phẩm";
        return View(viewModel);
    }
    private SanPhamHienThi GetSingleSanPhamHienThi(string id, DateTime ngayHienTai)
    {
        var sp = db.SAN_PHAM
            .Include(s => s.HANG_SAN_XUAT)
            .Include(s => s.HINH_ANH)
            .Include(s => s.BIEN_THE_SP)
            .FirstOrDefault(s => s.Ma_San_Pham == id);

        if (sp == null) return null;

        BIEN_THE_SP bienTheThapNhat = null;
        decimal giaGocThapNhat = 0;
        decimal giaThucTeThapNhat = decimal.MaxValue;
        string nhanKhuyenMaiThapNhat = "";

        if (sp.BIEN_THE_SP != null && sp.BIEN_THE_SP.Any())
        {
            var listMaBT = sp.BIEN_THE_SP.Select(b => b.Ma_Bien_The).ToList();

            var activeKmDict = (from kmSp in db.CTKM_SAN_PHAM
                                join km in db.CT_KHUYEN_MAI on kmSp.Ma_CTKM equals km.Ma_CTKM
                                where listMaBT.Contains(kmSp.Ma_Doi_Tuong)
                                   && kmSp.Loai_Doi_Tuong == "BIEN_THE"
                                   && km.Ngay_Bat_Dau_CT <= ngayHienTai
                                   && km.Ngay_Ket_Thuc_CT >= ngayHienTai
                                select kmSp).ToDictionary(k => k.Ma_Doi_Tuong, v => v);

            foreach (var bt in sp.BIEN_THE_SP)
            {
                decimal gGoc = bt.Gia_Goc;
                decimal gThucTe = gGoc;
                string nhanKM = "";

                if (activeKmDict.ContainsKey(bt.Ma_Bien_The) && gGoc > 0)
                {
                    var km = activeKmDict[bt.Ma_Bien_The];
                    if (km.Don_Vi == "%")
                    {
                        gThucTe = gGoc - (gGoc * (km.Muc_Giam_Gia / 100m));
                        nhanKM = $"-{km.Muc_Giam_Gia:0}%";
                    }
                    else if (km.Don_Vi == "VND" || km.Don_Vi == "Đồng")
                    {
                        gThucTe = Math.Max(0, gGoc - km.Muc_Giam_Gia);
                        nhanKM = "Khuyến mãi";
                    }
                }

                if (gThucTe < giaThucTeThapNhat)
                {
                    giaThucTeThapNhat = gThucTe;
                    giaGocThapNhat = gGoc;
                    nhanKhuyenMaiThapNhat = nhanKM;
                    bienTheThapNhat = bt;
                }
            }
        }

        if (giaThucTeThapNhat == decimal.MaxValue)
        {
            giaThucTeThapNhat = 0;
        }

        return new SanPhamHienThi
        {
            Ma_San_Pham = sp.Ma_San_Pham,
            Ma_Danh_Muc = sp.Ma_Danh_Muc,
            Ten_San_Pham = sp.Ten_San_Pham,
            Ten_Hang_SX = sp.HANG_SAN_XUAT?.Ten_Hang_SX ?? "---",
            Anh_Dai_Dien = sp.HINH_ANH.FirstOrDefault()?.Duong_Dan_HA,
            Mo_Ta = sp.Mo_Ta,
            Gia_Goc = giaGocThapNhat,
            Gia_Ban_Thuc_Te = giaThucTeThapNhat,
            Nhan_Khuyen_Mai = nhanKhuyenMaiThapNhat,
            So_Luong_Kho = bienTheThapNhat != null ? bienTheThapNhat.So_Luong_Kho : 0
        };
    }

    [HttpGet]
    [Authorize(Roles = "Customer")]
    public ActionResult ProfileKhachHang()
    {// Lấy ClaimsIdentity của User hiện tại từ Cookie
        var identity = User.Identity as ClaimsIdentity;
        if (identity == null || !identity.IsAuthenticated)
        {
            return RedirectToAction("Login", "Account");
        }

        // Lấy Ma_Khach_Hang từ ClaimTypes.NameIdentifier đã ghi ở hàm Login
        string maKhachHang = identity.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(maKhachHang))
        {
            return RedirectToAction("Login", "Account");
        }

        // Truy vấn dữ liệu mới nhất từ Database
        KHACH_HANG kh = db.KHACH_HANG
            .FirstOrDefault(k => k.Ma_Khach_Hang == maKhachHang);
        if (kh == null)
        {
            return RedirectToAction("Index");
        }
        var viewModel = new KhachHangViewModel
        {
            Ma_Khach_Hang = kh.Ma_Khach_Hang,
            Ho_Va_Ten = kh.Ho_Va_Ten,
            So_Dien_Thoai = kh.So_Dien_Thoai,
            Email = kh.Email,
            Dia_Chi = kh.Dia_Chi,
        };
        return View(viewModel);
    }
    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> CapNhatProfile(KhachHangViewModel model)
    {
        // 1. Lấy thông tin User hiện tại 
        var identity = User.Identity as ClaimsIdentity;
        if (identity == null || !identity.IsAuthenticated)
        {
            return RedirectToAction("Login", "Account");
        }

        string maKhachHang = identity.FindFirstValue(ClaimTypes.NameIdentifier);
        // Kiểm tra tính hợp lệ của Model
        if (!ModelState.IsValid)
        {
            return View("ProfileKhachHang", model);
        }

        // 2. Kiểm tra SĐT hoặc Email có bị trùng không
        bool isPhoneExist = db.KHACH_HANG.Any(k => k.So_Dien_Thoai == model.So_Dien_Thoai && k.Ma_Khach_Hang != maKhachHang);
        if (isPhoneExist)
        {
            ModelState.AddModelError("So_Dien_Thoai", "Số điện thoại này đã được sử dụng bởi tài khoản khác.");
        }

        bool isEmailExist = db.KHACH_HANG.Any(k => k.Email == model.Email && k.Ma_Khach_Hang != maKhachHang);
        if (isEmailExist)
        {
            ModelState.AddModelError("Email", "Email này đã được sử dụng bởi tài khoản khác.");
        }

        // Nếu dính lỗi validate nghiệp vụ -> Trả lại View cùng thông báo lỗi
        if (!ModelState.IsValid)
        {
            return View("ProfileKhachHang", model);
        }

        // 3. Truy vấn bản ghi từ Database để cập nhật
        var khInDb = db.KHACH_HANG.FirstOrDefault(k => k.Ma_Khach_Hang == maKhachHang);
        if (khInDb == null)
        {
            return RedirectToAction("Index", "Home");
        }

        // Cập nhật thông tin vào DB
        khInDb.Ho_Va_Ten = model.Ho_Va_Ten;
        khInDb.So_Dien_Thoai = model.So_Dien_Thoai;
        khInDb.Email = model.Email;
        khInDb.Dia_Chi = model.Dia_Chi;

        db.SaveChanges();
        var newClaims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, khInDb.Ma_Khach_Hang),
        new Claim(ClaimTypes.Name, khInDb.Ho_Va_Ten),
        new Claim(ClaimTypes.Email, khInDb.Email),
        new Claim(ClaimTypes.Role, "Customer")
    };

        var newIdentity = new ClaimsIdentity(newClaims, DefaultAuthenticationTypes.ApplicationCookie);

        // Ghi lại Cookie OWIN
        var authManager = HttpContext.GetOwinContext().Authentication;
        authManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
        authManager.SignIn(new AuthenticationProperties { IsPersistent = true }, newIdentity);

        // Cập nhật lại Session tương ứng 
        Session["CustomerName"] = khInDb.Ho_Va_Ten;
        Session["TenKhachHang"] = khInDb.Ho_Va_Ten;

        // 5. Thông báo thành công và Redirect lại trang Profile (Pattern Post-Redirect-Get)
        TempData["SuccessMessage"] = "Cập nhật thông tin cá nhân thành công!";
        return RedirectToAction("ProfileKhachHang");
    }
    //Tìm kiếm nhanh
    [HttpGet]
    public JsonResult GlobalSearch(string q, int page = 1)
    {
        int pageSize = 10;
        if (string.IsNullOrWhiteSpace(q))
        {
            return Json(new { results = new object[] { } }, JsonRequestBehavior.AllowGet);
        }

        var query = db.SAN_PHAM
            .Where(s => s.Ten_San_Pham.Contains(q) || s.Ma_San_Pham.Contains(q))
            .Select(s => new
            {
                id = s.Ma_San_Pham,
                text = s.Ten_San_Pham
            });

        var totalCount = query.Count();
        var results = query
            .OrderBy(s => s.text)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Json(new
        {
            results = results,
            pagination = new { more = (page * pageSize) < totalCount }
        }, JsonRequestBehavior.AllowGet);
    }

    // 2. Gợi ý biến thể (Dành riêng cho các màn hình chọn biến thể nhanh)
    [HttpGet]
    public JsonResult SearchVariants(string q)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return Json(new { results = new object[] { } }, JsonRequestBehavior.AllowGet);
        }

        var results = db.BIEN_THE_SP
            .Where(b => b.Ma_Bien_The.Contains(q)
                     || b.SAN_PHAM.Ten_San_Pham.Contains(q))
            .Select(b => new
            {
                id = b.Ma_Bien_The,
                text = b.SAN_PHAM.Ten_San_Pham + " - " + (b.MAU_SAC.Ten_Mau == "None" ?"": b.MAU_SAC.Ten_Mau ) + " " + (b.DUNGLUONG.Dung_Luong=="None" ? "" : b.DUNGLUONG.Dung_Luong ) + " (" + b.SKU + ")"
            })
            .Take(15)
            .ToList();

        return Json(new { results = results }, JsonRequestBehavior.AllowGet);
    }
}