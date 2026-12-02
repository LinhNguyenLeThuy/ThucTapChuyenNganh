CREATE DATABASE WebTMDT;
GO
USE WebTMDT;
GO
CREATE TABLE NHOM_QUYEN (
    Ma_Nhom_Quyen VARCHAR(6) PRIMARY KEY,      -- vd: NQ0001
    Ten_Nhom_Quyen NVARCHAR(50) NOT NULL UNIQUE,
    Mo_Ta NVARCHAR(255) NULL
);

CREATE TABLE MENU (
    Ma_Menu VARCHAR(7) PRIMARY KEY,            -- vd: MN00001
    Ten_Menu NVARCHAR(100) NOT NULL UNIQUE,
    Duong_Dan_URL VARCHAR(150) NOT NULL
);

CREATE TABLE CHUC_NANG (
    Ma_Chuc_Nang VARCHAR(100) PRIMARY KEY,     -- vd: DUYET_DON_COD, PRODUCT_DELETE
    Ten_Chuc_Nang NVARCHAR(100) NOT NULL
);
CREATE TABLE PHUONG_THUC_TT (
    Ma_PTTT VARCHAR(6) PRIMARY KEY,			--vd: PTTT01
    Ten_PTTT NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE TRANG_THAI_DH (
    Ma_TTDH VARCHAR(6) PRIMARY KEY,
    Ten_TTDH NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE HANG_SAN_XUAT (
    Ma_Hang_SX VARCHAR(6) PRIMARY KEY,		--vd: HSX001
    Ten_Hang_SX NVARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE DANH_MUC (
    Ma_Danh_Muc VARCHAR(6) PRIMARY KEY,		--vd: DM0001
    Ten_Danh_Muc NVARCHAR(100) NOT NULL,
    Duong_Dan VARCHAR(150) NOT NULL UNIQUE, 
    Ma_DM_Cha VARCHAR(6) NULL,
    CONSTRAINT FK_DanhMuc_Cha FOREIGN KEY (Ma_DM_Cha) REFERENCES DANH_MUC(Ma_Danh_Muc) ON DELETE NO ACTION 
	--Không cho xóa nếu DM cha đó đang có các danh mục con trỏ vào
);

CREATE TABLE THONG_SO_KY_THUAT (
    Ma_TSKT VARCHAR(6) PRIMARY KEY,			--vd: TS0001
    Ten_TSKT NVARCHAR(150) NOT NULL UNIQUE 
);

CREATE TABLE CT_KHUYEN_MAI (
    Ma_CTKM VARCHAR(6) PRIMARY KEY,			--vd: KM0001
    Ten_CTKM NVARCHAR(150) NOT NULL,
    Noi_Dung_CT NVARCHAR(MAX) NULL,
    Dieu_Khoan NVARCHAR(MAX) NULL,
    Anh_Banner VARCHAR(255) NULL,
    Ngay_Bat_Dau_CT DATETIME NOT NULL,
    Ngay_Ket_Thuc_CT DATETIME NOT NULL
);

CREATE TABLE QUAN_TRI (
    Ma_Quan_Tri VARCHAR(7) PRIMARY KEY,        -- vd: QT00001
    Ho_Va_Ten NVARCHAR(100) NOT NULL,
    So_Dien_Thoai VARCHAR(15) NOT NULL UNIQUE,
    Email VARCHAR(100) NOT NULL UNIQUE,
    Dia_Chi NVARCHAR(255) NULL,
    Mat_Khau VARCHAR(255) NOT NULL
);

CREATE TABLE KHACH_HANG (
    Ma_Khach_Hang VARCHAR(7) PRIMARY KEY,	--vd: KH00001
    Ho_Va_Ten NVARCHAR(100) NOT NULL,
    So_Dien_Thoai VARCHAR(15) NOT NULL UNIQUE,
    Email VARCHAR(100) NOT NULL UNIQUE,
    Dia_Chi NVARCHAR(255) NULL,
    Mat_Khau VARCHAR(255) NOT NULL,			-- Lưu trữ chuỗi đã mã hóa (Hash)
);

CREATE TABLE SAN_PHAM (
    Ma_San_Pham VARCHAR(7) PRIMARY KEY,		--vd: SP00001
    Ten_San_Pham NVARCHAR(150) NOT NULL,
    Mo_Ta NVARCHAR(MAX) NULL,
    Ma_Hang_SX VARCHAR(6) NOT NULL,
    Ma_Danh_Muc VARCHAR(6) NOT NULL,
    CONSTRAINT FK_SanPham_HangSX FOREIGN KEY (Ma_Hang_SX) REFERENCES HANG_SAN_XUAT(Ma_Hang_SX),
    CONSTRAINT FK_SanPham_DanhMuc FOREIGN KEY (Ma_Danh_Muc) REFERENCES DANH_MUC(Ma_Danh_Muc)
);

CREATE TABLE BIEN_THE_SP (
    Ma_Bien_The VARCHAR(12) PRIMARY KEY,	--vd: BT01_SP00001
    Ma_San_Pham VARCHAR(7) NOT NULL,
    Mau_Sac NVARCHAR(50) NOT NULL,
    Dung_Luong VARCHAR(50) NOT NULL,
    Gia_Goc DECIMAL(14, 2) NOT NULL CHECK (Gia_Goc >= 0),
    So_Luong_Kho INT NOT NULL CHECK (So_Luong_Kho >= 0),
    CONSTRAINT FK_BienThe_SanPham FOREIGN KEY (Ma_San_Pham) REFERENCES SAN_PHAM(Ma_San_Pham) ON DELETE CASCADE 
	--Khi xóa 1 sp, các biến thể con của sp đó cũng bị xóa
);

CREATE TABLE HINH_ANH (
    Ma_Hinh_Anh VARCHAR(12) PRIMARY KEY,	--vd: HA01_SP00001
    Duong_Dan_HA VARCHAR(255) NOT NULL,
    Ma_San_Pham VARCHAR(7) NOT NULL,
    CONSTRAINT FK_HinhAnh_SanPham FOREIGN KEY (Ma_San_Pham) REFERENCES SAN_PHAM(Ma_San_Pham) ON DELETE CASCADE
);

CREATE TABLE CHI_TIET_THONG_SO (
    Ma_San_Pham VARCHAR(7) NOT NULL,
    Ma_TSKT VARCHAR(6) NOT NULL,
    Noi_Dung NVARCHAR(MAX) NOT NULL, 
    PRIMARY KEY (Ma_San_Pham, Ma_TSKT),
    CONSTRAINT FK_ChiTiet_SanPham FOREIGN KEY (Ma_San_Pham) REFERENCES SAN_PHAM(Ma_San_Pham) ON DELETE CASCADE,
    CONSTRAINT FK_ChiTiet_TSKT FOREIGN KEY (Ma_TSKT) REFERENCES THONG_SO_KY_THUAT(Ma_TSKT) ON DELETE CASCADE
);

CREATE TABLE CTKM_SAN_PHAM (
    Ma_CTKM VARCHAR(6) NOT NULL,
    Ma_San_Pham VARCHAR(7) NOT NULL,
    Muc_Giam_Gia DECIMAL(10,2) NOT NULL CHECK (Muc_Giam_Gia > 0), 
    Don_Vi NVARCHAR(20) NOT NULL,
    PRIMARY KEY (Ma_CTKM, Ma_San_Pham),
    CONSTRAINT FK_KM_SP_CTKM FOREIGN KEY (Ma_CTKM) REFERENCES CT_KHUYEN_MAI(Ma_CTKM) ON DELETE CASCADE,
    CONSTRAINT FK_KM_SP_SanPham FOREIGN KEY (Ma_San_Pham) REFERENCES SAN_PHAM(Ma_San_Pham) ON DELETE CASCADE
);

CREATE TABLE GIO_HANG (
    Ma_Khach_Hang VARCHAR(7) NOT NULL,
    Ma_Bien_The VARCHAR(12) NOT NULL,
    So_Luong_Chon INT NOT NULL CHECK (So_Luong_Chon >= 1), 
    PRIMARY KEY (Ma_Khach_Hang, Ma_Bien_The),
    CONSTRAINT FK_GioHang_KhachHang FOREIGN KEY (Ma_Khach_Hang) REFERENCES KHACH_HANG(Ma_Khach_Hang) ON DELETE CASCADE,
    CONSTRAINT FK_GioHang_BienThe FOREIGN KEY (Ma_Bien_The) REFERENCES BIEN_THE_SP(Ma_Bien_The) ON DELETE CASCADE
);

CREATE TABLE DON_HANG (
    Ma_Don_Hang VARCHAR(10) PRIMARY KEY,	--vd: DH00000001
    Ten_Nguoi_Nhan NVARCHAR(100) NOT NULL,
    SDT_Nhan VARCHAR(15) NOT NULL,          
    Dia_Chi_Giao NVARCHAR(255) NOT NULL,
    Anh_Bill_CK VARCHAR(255) NULL,			-- Lưu link ảnh bill chuyển khoản
    Ngay_Dat DATETIME NOT NULL DEFAULT GETDATE(),
    Ghi_Chu NVARCHAR(MAX) NULL,
    Ma_Khach_Hang VARCHAR(7) NULL,			-- Lưu mã Khách Hàng đặt đơn hàng
    Ma_PTTT VARCHAR(6) NOT NULL,
	Ma_TTDH VARCHAR(6) NOT NULL,
    CONSTRAINT FK_DonHang_KhachHang FOREIGN KEY (Ma_Khach_Hang) REFERENCES KHACH_HANG(Ma_Khach_Hang) ON DELETE SET NULL,
    CONSTRAINT FK_DonHang_PTTT FOREIGN KEY (Ma_PTTT) REFERENCES PHUONG_THUC_TT(Ma_PTTT),
	CONSTRAINT FK_DonHang_TTDH FOREIGN KEY (Ma_TTDH) REFERENCES TRANG_THAI_DH(Ma_TTDH)
);

CREATE TABLE CHI_TIET_DON_HANG (
    Ma_Don_Hang VARCHAR(10) NOT NULL,
    Ma_Bien_The VARCHAR(12) NOT NULL,
    So_Luong_Mua INT NOT NULL CHECK (So_Luong_Mua >= 1), 
    Gia_Mua DECIMAL(14,2) NOT NULL CHECK (Gia_Mua >= 0), 
    PRIMARY KEY (Ma_Don_Hang, Ma_Bien_The),
    CONSTRAINT FK_ChiTietDH_DonHang FOREIGN KEY (Ma_Don_Hang) REFERENCES DON_HANG(Ma_Don_Hang) ON DELETE CASCADE,
    CONSTRAINT FK_ChiTietDH_BienThe FOREIGN KEY (Ma_Bien_The) REFERENCES BIEN_THE_SP(Ma_Bien_The)
);

CREATE TABLE LICH_SU_DON_HANG (
    Ma_LSDH VARCHAR(10) PRIMARY KEY,		--vd: LSDH000001
    Ghi_Chu NVARCHAR(MAX) NULL,				-- Lý do giao hàng lỗi hoặc ghi chú của NVVC
    Thoi_Gian DATETIME NOT NULL DEFAULT GETDATE(),
    Ma_Don_Hang VARCHAR(10) NOT NULL,
    Ma_Quan_Tri VARCHAR(7) NOT NULL,		-- Xác định NVVC hoặc Admin cập nhật tiến độ
    Ma_TTDH VARCHAR(6) NOT NULL,
    CONSTRAINT FK_LichSu_DonHang FOREIGN KEY (Ma_Don_Hang) REFERENCES DON_HANG(Ma_Don_Hang) ON DELETE CASCADE,
    CONSTRAINT FK_LichSu_QuanTri FOREIGN KEY (Ma_Quan_Tri) REFERENCES QUAN_TRI(Ma_Quan_Tri),
    CONSTRAINT FK_LichSu_TrangThai FOREIGN KEY (Ma_TTDH) REFERENCES TRANG_THAI_DH(Ma_TTDH)
);

CREATE TABLE QUAN_TRI_NHOM_QUYEN (
    Ma_Quan_Tri VARCHAR(7) NOT NULL,
    Ma_Nhom_Quyen VARCHAR(6) NOT NULL,
    PRIMARY KEY (Ma_Quan_Tri, Ma_Nhom_Quyen),
    CONSTRAINT FK_QTNQ_QuanTri FOREIGN KEY (Ma_Quan_Tri) REFERENCES QUAN_TRI(Ma_Quan_Tri) ON DELETE CASCADE,
    CONSTRAINT FK_QTNQ_NhomQuyen FOREIGN KEY (Ma_Nhom_Quyen) REFERENCES NHOM_QUYEN(Ma_Nhom_Quyen) ON DELETE CASCADE
);

CREATE TABLE NHOM_QUYEN_CHUC_NANG (
    Ma_Nhom_Quyen VARCHAR(6) NOT NULL,
    Ma_Chuc_Nang VARCHAR(100) NOT NULL,
    PRIMARY KEY (Ma_Nhom_Quyen, Ma_Chuc_Nang),
    CONSTRAINT FK_NQMENU_NhomQuyen FOREIGN KEY (Ma_Nhom_Quyen) REFERENCES NHOM_QUYEN(Ma_Nhom_Quyen) ON DELETE CASCADE,
    CONSTRAINT FK_NQCN_ChucNang FOREIGN KEY (Ma_Chuc_Nang) REFERENCES CHUC_NANG(Ma_Chuc_Nang) ON DELETE CASCADE
);

CREATE TABLE MENU_CHUC_NANG (
    Ma_Menu VARCHAR(7) NOT NULL,
    Ma_Chuc_Nang VARCHAR(100) NOT NULL,
    PRIMARY KEY (Ma_Menu, Ma_Chuc_Nang),
    CONSTRAINT FK_MENUCN_Menu FOREIGN KEY (Ma_Menu) REFERENCES MENU(Ma_Menu) ON DELETE CASCADE,
    CONSTRAINT FK_MENUCN_ChucNang FOREIGN KEY (Ma_Chuc_Nang) REFERENCES CHUC_NANG(Ma_Chuc_Nang) ON DELETE CASCADE
);
CREATE TABLE MAU_SAC(
	Ma_Mau VARCHAR(6) NOT NULL PRIMARY KEY,
	Ten_Mau NVARCHAR(100) NOT NULL,
	Ma_HEX VARCHAR(7) UNIQUE,
)
CREATE TABLE DUNGLUONG(
	Ma_Dung_Luong VARCHAR(6) NOT NULL PRIMARY KEY,
	Dung_Luong NVARCHAR(100) UNIQUE,
)
USE WebTMDT;
GO


INSERT INTO PHUONG_THUC_TT (Ma_PTTT, Ten_PTTT) VALUES 
('PTTT01', N'Thanh toán tiền mặt khi nhận hàng (COD)'),
('PTTT02', N'Chuyển khoản qua ngân hàng (QR Code)');

INSERT INTO TRANG_THAI_DH (Ma_TTDH, Ten_TTDH) VALUES 
('TTDH01', N'Chờ duyệt'),
('TTDH02', N'Chờ giao hàng'),
('TTDH03', N'Đang giao hàng'),
('TTDH04', N'Đã giao hàng thành công'),
('TTDH05', N'Đã hủy'),
('TTDH06', N'Chờ thanh toán');

INSERT INTO HANG_SAN_XUAT (Ma_Hang_SX, Ten_Hang_SX) VALUES 
('HSX001', N'Apple'),
('HSX002', N'Xiaomi'),
('HSX003', N'Samsung');

INSERT INTO THONG_SO_KY_THUAT (Ma_TSKT, Ten_TSKT) VALUES 
('TS0001', N'Chip xử lý (CPU)'),
('TS0002', N'Dung lượng RAM'),
('TS0003', N'Công nghệ màn hình'),
('TS0004', N'Dung lượng Pin');

INSERT INTO CT_KHUYEN_MAI (Ma_CTKM, Ten_CTKM, Noi_Dung_CT, Dieu_Khoan, Anh_Banner, Ngay_Bat_Dau_CT, Ngay_Ket_Thuc_CT) VALUES 
('KM0001', N'Siêu Sale Hè Đổ Bộ 2026', N'Giảm giá trực tiếp cho các dòng điện thoại hot nhất', N'Không áp dụng đồng thời với voucher khác', 'banner_he_2026.png', '2026-06-01 00:00:00', '2026-08-31 23:59:59'),
('KM0002', N'Chào Mừng Năm Học Mới', N'Ưu đãi đặc quyền dành cho học sinh sinh viên', N'Yêu cầu thẻ học sinh/sinh viên khi nhận quà', 'banner_back2school.png', '2026-08-15 00:00:00', '2026-09-30 23:59:59');

INSERT INTO NHOM_QUYEN (Ma_Nhom_Quyen, Ten_Nhom_Quyen, Mo_Ta) VALUES 
('NQ0001', N'Quản Trị Hệ Thống', N'Toàn quyền cấu hình hệ thống và nhân sự'),
('NQ0002', N'Bộ Phận Quản Lý Đơn Hàng', N'Tiếp nhận, gọi điện xác nhận và duyệt thanh toán'),
('NQ0003', N'Bộ Phận Vận Chuyển (Shipper)', N'Nhận đơn tại kho và cập nhật tiến độ giao nhận');

INSERT INTO MENU (Ma_Menu, Ten_Menu, Duong_Dan_URL) VALUES 
('MN00001', N'Tổng quan hệ thống', '/Admin/Dashboard'),
('MN00002', N'Quản lý sản phẩm', '/Admin/Product'),
('MN00003', N'Quản lý đơn hàng', '/Admin/Order'),
('MN00004', N'Danh sách chờ giao (Shipper)', '/Admin/Shipping');

INSERT INTO CHUC_NANG (Ma_Chuc_Nang, Ten_Chuc_Nang) VALUES 
('XEM_DSSP', N'Xem danh sách sản phẩm'),
('THEM_SP', N'Thêm mới sản phẩm'),
('XOA_SP', N'Xóa sản phẩm'),
('XEM_CTDH', N'Xem chi tiết đơn hàng'),
('XEM_TTGH', N'Xem thông tin giao hàng'),
('DUYET_COD', N'Phê duyệt đơn hàng COD'),
('DUYET_BILLCK', N'Duyệt bill chuyển khoản ngân hàng'),
('CAP_NHAT_GH', N'Cập nhật tiến độ giao hàng');

INSERT INTO NHOM_QUYEN_CHUC_NANG(Ma_Nhom_Quyen, Ma_Chuc_Nang) VALUES 
('NQ0001', 'XEM_DSSP'), ('NQ0001', 'THEM_SP'), ('NQ0001', 'XOA_SP'), ('NQ0001', 'XEM_CTDH'),('NQ0001', 'DUYET_COD'), ('NQ0001', 'DUYET_BILLCK'),-- Admin 
('NQ0003', 'CAP_NHAT_GH'), ('NQ0003', 'XEM_TTGH'), -- Shipper
('NQ0002', 'DUYET_COD'), ('NQ0002', 'DUYET_BILLCK'); -- QLĐH

-- Bảng trung gian MENU_CHUC_NANG (Nhiều - Nhiều)
INSERT INTO MENU_CHUC_NANG (Ma_Menu, Ma_Chuc_Nang) VALUES 
('MN00002', 'XEM_DSSP'), ('MN00002', 'THEM_SP'), ('MN00002', 'XOA_SP'),
('MN00003', 'XEM_CTDH'), ('MN00003', 'DUYET_COD'), ('MN00003', 'DUYET_BILLCK'),
('MN00004', 'XEM_TTGH'), ('MN00004', 'CAP_NHAT_GH');


-- Bảng QUAN_TRI
INSERT INTO QUAN_TRI (Ma_Quan_Tri, Ho_Va_Ten, So_Dien_Thoai, Email, Dia_Chi, Mat_Khau) VALUES 
('QT00001', N'Nguyễn Văn An', '0901112223', 'admin@webtmdt.com', N'Hà Nội', '123456'),
('QT00002', N'Lê Thùy Lam', '0904445556', 'nv_duyetdon@webtmdt.com', N'Hải Phòng', '123456'),
('QT00003', N'Trần Văn Danh', '0907778889', 'shipper1@webtmdt.com', N'Nha Trang', '123456'),
('QT00004', N'Vũ Hoàng Mai', '0909990001', 'shipper2@webtmdt.com', N'TP. Hồ Chí Minh', '123456');

-- Bảng trung gian QUAN_TRI_NHOM_QUYEN (Nhiều - Nhiều)
INSERT INTO QUAN_TRI_NHOM_QUYEN (Ma_Quan_Tri, Ma_Nhom_Quyen) VALUES 
('QT00001', 'NQ0001'), 
('QT00002', 'NQ0002'), 
('QT00003', 'NQ0003'),
('QT00004', 'NQ0003'); 

-- Bảng KHACH_HANG
INSERT INTO KHACH_HANG (Ma_Khach_Hang, Ho_Va_Ten, So_Dien_Thoai, Email, Dia_Chi, Mat_Khau) VALUES 
('KH00001', N'Nguyễn Lê Thùy Linh', '0912345678', 'thuylinh@gmail.com', N'12 Chợ Đầm, Nha Trang, Khánh Hòa', '123456'),
('KH00002', N'Phạm Minh Hoàng', '0987654321', 'hoangpm@gmail.com', N'45 Lê Lợi, Quận 1, TP. HCM', '123456'),
('KH00003', N'Trần Thu Hà', '0933445566', 'hattran@gmail.com', N'78 Cầu Giấy, Hà Nội', '123456');


-- Bảng DANH_MUC
INSERT INTO DANH_MUC (Ma_Danh_Muc, Ten_Danh_Muc, Duong_Dan, Ma_DM_Cha) VALUES 
('DM0001', N'Điện thoại', 'dien-thoai', NULL),
('DM0002', N'Điện thoại Apple', 'dien-thoai-apple', 'DM0001'),
('DM0003', N'Điện thoại Samsung', 'dien-thoai-samsung', 'DM0001'),
('DM0004', N'Điện thoại Xiaomi', 'dien-thoai-xiaomi', 'DM0001');

-- Bảng SAN_PHAM
INSERT INTO SAN_PHAM (Ma_San_Pham, Ten_San_Pham, Mo_Ta, Ma_Hang_SX, Ma_Danh_Muc) VALUES 
('SP00001', N'iPhone 17 Pro Max', N'Flagship đỉnh cao công nghệ năm 2026 từ nhà Apple.', 'HSX001', 'DM0002'),
('SP00002', N'Xiaomi 17T Pro', N'Quái vật cấu hình, sạc siêu nhanh thách thức giới hạn.', 'HSX002', 'DM0003');

-- Bảng BIEN_THE_SP
INSERT INTO BIEN_THE_SP (Ma_Bien_The, Ma_San_Pham, Mau_Sac, Dung_Luong, Gia_Goc, So_Luong_Kho) VALUES 
('BT01_SP00001', 'SP00001', N'Vàng Titan', '256GB', 34990000.00, 15),
('BT02_SP00001', 'SP00001', N'Xanh Titanium', '512GB', 39990000.00, 8),
('BT01_SP00002', 'SP00002', N'Đen Bóng', '256GB', 16990000.00, 25),
('BT02_SP00002', 'SP00002', N'Bạc Tuyết', '512GB', 19490000.00, 0); -- Hết hàng để test logic ui validation

-- Bảng HINH_ANH
INSERT INTO HINH_ANH (Ma_Hinh_Anh, Duong_Dan_HA, Ma_San_Pham) VALUES 
('HA01_SP00001', 'iphone17_front.jpg', 'SP00001'),
('HA02_SP00001', 'iphone17_back.jpg', 'SP00001'),
('HA01_SP00002', 'xiaomi17t_main.jpg', 'SP00002');

-- Bảng CHI_TIET_THONG_SO
INSERT INTO CHI_TIET_THONG_SO (Ma_San_Pham, Ma_TSKT, Noi_Dung) VALUES 
('SP00001', 'TS0001', N'Apple A20 Bionic (3nm)'),
('SP00001', 'TS0002', N'12 GB RAM'),
('SP00001', 'TS0003', N'Super Retina XDR OLED ProMotion 120Hz'),
('SP00002', 'TS0001', N'MediaTek Dimensity 9500 Ultra'),
('SP00002', 'TS0002', N'16 GB RAM'),
('SP00004', 'TS0004', N'5500 mAh - Sạc siêu nhanh 120W');

-- Bảng CTKM_SAN_PHAM
INSERT INTO CTKM_SAN_PHAM (Ma_CTKM, Ma_San_Pham, Muc_Giam_Gia, Don_Vi) VALUES 
('KM0001', 'SP00001', 1500000.00, N'VND'), -- Giảm thẳng 1.5 triệu cho iPhone 17
('KM0001', 'SP00002', 10.00, N'%');       -- Giảm 10% cho Xiaomi 17T


-- Bảng GIO_HANG
INSERT INTO GIO_HANG (Ma_Khach_Hang, Ma_Bien_The, So_Luong_Chon) VALUES 
('KH00001', 'BT01_SP00001', 1),
('KH00002', 'BT01_SP00002', 2);

--Đơn hàng COD - Đang tiến hành giao hàng
INSERT INTO DON_HANG (Ma_Don_Hang, Ten_Nguoi_Nhan, SDT_Nhan, Dia_Chi_Giao, Anh_Bill_CK, Ngay_Dat, Ghi_Chu, Ma_Khach_Hang, Ma_PTTT, Ma_TTDH) VALUES 
('DH00000001', N'Nguyễn Lê Thùy Linh', '0912345678', N'12 Chợ Đầm, Nha Trang, Khánh Hòa', NULL, '2026-07-01 09:00:00', N'Giao giờ hành chính giúp em', 'KH00001', 'PTTT01', 'TTDH03');

INSERT INTO CHI_TIET_DON_HANG (Ma_Don_Hang, Ma_Bien_The, So_Luong_Mua, Gia_Mua) VALUES 
('DH00000001', 'BT01_SP00001', 1, 33490000.00); -- Đã chốt trừ khuyến mãi

INSERT INTO LICH_SU_DON_HANG (Ma_LSDH, Ghi_Chu, Thoi_Gian, Ma_Don_Hang, Ma_Quan_Tri, Ma_TTDH) VALUES 
('LS00000001', N'Hệ thống tạo đơn thành công', '2026-07-01 09:00:00', 'DH00000001', 'QT00001', 'TTDH01'),
('LS00000002', N'Đã gọi xác nhận và duyệt đơn hàng COD', '2026-07-01 10:15:00', 'DH00000001', 'QT00002', 'TTDH02'),
('LS00000003', N'Bưu tá nhận hàng, bắt đầu đi giao', '2026-07-02 08:30:00', 'DH00000001', 'QT00003', 'TTDH03');


--Đơn chuyển khoản ngân hàng - Đã giao hàng thành công
INSERT INTO DON_HANG (Ma_Don_Hang, Ten_Nguoi_Nhan, SDT_Nhan, Dia_Chi_Giao, Anh_Bill_CK, Ngay_Dat, Ghi_Chu, Ma_Khach_Hang, Ma_PTTT, Ma_TTDH) VALUES 
('DH00000002', N'Phạm Minh Hoàng', '0987654321', N'45 Lê Lợi, Quận 1, TP. HCM', 'bill_chuyenkhoan_283.png', '2026-07-01 14:20:00', N'Gói bọc chống sốc kỹ', 'KH00002', 'PTTT02', 'TTDH04');

INSERT INTO CHI_TIET_DON_HANG (Ma_Don_Hang, Ma_Bien_The, So_Luong_Mua, Gia_Mua) VALUES 
('DH00000002', 'BT01_SP00002', 1, 15291000.00);

INSERT INTO LICH_SU_DON_HANG (Ma_LSDH, Ghi_Chu, Thoi_Gian, Ma_Don_Hang, Ma_Quan_Tri, Ma_TTDH) VALUES 
('LS00000004', N'Khách hàng đặt đơn và tải ảnh biên lai', '2026-07-01 14:20:00', 'DH00000002', 'QT00001', 'TTDH01'),
('LS00000005', N'Đã đối soát biến động tài khoản ngân hàng thực tế, xác nhận khớp dòng tiền', '2026-07-01 15:00:00', 'DH00000002', 'QT00002', 'TTDH02'),
('LS00000006', N'Bưu tá lấy hàng từ kho tổng TP.HCM', '2026-07-01 16:45:00', 'DH00000002', 'QT00004', 'TTDH03'),
('LS00000007', N'Khách đã kiểm tra và ký nhận đầy đủ. Số tiền thu hộ: 0đ', '2026-07-02 11:15:00', 'DH00000002', 'QT00004', 'TTDH04');


--Đơn hàng của Khách vãng lai - Đã cập nhật sự cố trung gian để test tính năng tra cứu bằng SĐT
INSERT INTO DON_HANG (Ma_Don_Hang, Ten_Nguoi_Nhan, SDT_Nhan, Dia_Chi_Giao, Anh_Bill_CK, Ngay_Dat, Ghi_Chu, Ma_Khach_Hang, Ma_PTTT, Ma_TTDH) VALUES 
('DH00000003', N'Mai Văn Hà', '0911556677', N'99 Trần Phú, Lộc Thọ, Nha Trang', NULL, '2026-07-02 11:00:00', N'Cần gấp trong ngày', NULL, 'PTTT01', 'TTDH03'); -- Ma_Khach_Hang = NULL

INSERT INTO CHI_TIET_DON_HANG (Ma_Don_Hang, Ma_Bien_The, So_Luong_Mua, Gia_Mua) VALUES 
('DH00000003', 'BT01_SP00001', 1, 33490000.00);

INSERT INTO LICH_SU_DON_HANG (Ma_LSDH, Ghi_Chu, Thoi_Gian, Ma_Don_Hang, Ma_Quan_Tri, Ma_TTDH) VALUES 
('LS00000008', N'Khách vãng lai đặt đơn trực tuyến thành công', '2026-07-02 11:00:00', 'DH00000003', 'QT00001', 'TTDH01'),
('LS00000009', N'Admin duyệt đơn trực tiếp ra bưu cục', '2026-07-02 11:30:00', 'DH00000003', 'QT00001', 'TTDH02'),
('LS00000010', N'Bưu tá bắt đầu đi giao gói hàng', '2026-07-02 14:00:00', 'DH00000003', 'QT00003', 'TTDH03'),
('LS00000011', N'Giao hàng không thành công: Khách thuê bao không liên lạc được, hẹn giao lại ngày mai', '2026-07-02 17:30:00', 'DH00000003', 'QT00003', 'TTDH03');
GO
INSERT INTO DON_HANG (Ma_Don_Hang, Ten_Nguoi_Nhan, SDT_Nhan, Dia_Chi_Giao, Anh_Bill_CK, Ngay_Dat, Ghi_Chu, Ma_Khach_Hang, Ma_PTTT, Ma_TTDH) VALUES 
('DH00000006', N'Mai Văn Thọ', '0921556688', N'81 Trần Phú, Nha Trang', NULL, '2026-07-07 7:00:00', N'Cần gấp trong ngày', NULL, 'PTTT01', 'TTDH01');


INSERT INTO MAU_SAC (Ma_Mau, Ten_Mau, Ma_HEX) VALUES 
('MS0001', N'Vàng Titan', '#D4AF37'),
('MS0002', N'Xanh Titanium', '#4682B4'),
('MS0003', N'Đen Bóng', '#000000'),
('MS0004', N'Bạc Tuyết', '#E5E4E2');

INSERT INTO DUNGLUONG (Ma_Dung_Luong, Dung_Luong) VALUES 
('DL0001', N'256GB'),
('DL0002', N'512GB'),
('DL0003', N'1TB');

GO
ALTER TABLE BIEN_THE_SP 
DROP COLUMN Mau_Sac, Dung_Luong;
GO
ALTER TABLE BIEN_THE_SP 
ADD Ma_Mau VARCHAR(6) NULL,
    Ma_Dung_Luong VARCHAR(6) NULL;
GO

ALTER TABLE BIEN_THE_SP
ADD CONSTRAINT FK_BienThe_MauSac FOREIGN KEY (Ma_Mau) REFERENCES MAU_SAC(Ma_Mau),
    CONSTRAINT FK_BienThe_DungLuong FOREIGN KEY (Ma_Dung_Luong) REFERENCES DUNGLUONG(Ma_Dung_Luong);
GO

USE WebTMDT;
GO

-- 1. Bảng lưu thông tin Combo
CREATE TABLE COMBO (
    Ma_Com_Bo VARCHAR(7) PRIMARY KEY,               -- vd: CB00001
    Ten_Com_Bo NVARCHAR(250) NOT NULL,
    Mo_Ta NVARCHAR(MAX) NULL,
    Hinh_Anh VARCHAR(255) NULL,
    Gia_Ban DECIMAL(14, 2) NOT NULL CHECK (Gia_Ban >= 0),
    Ma_Danh_Muc VARCHAR(6) NOT NULL DEFAULT 'COMBO',
    CONSTRAINT FK_Combo_DanhMuc FOREIGN KEY (Ma_Danh_Muc) REFERENCES DANH_MUC(Ma_Danh_Muc)
);
GO
CREATE TABLE CHI_TIET_COMBO (
    Ma_Com_Bo VARCHAR(7) NOT NULL,
    Ma_Bien_The VARCHAR(12) NOT NULL,
    So_Luong INT NOT NULL DEFAULT 1 CHECK (So_Luong >= 1),
    PRIMARY KEY (Ma_Com_Bo, Ma_Bien_The),
    CONSTRAINT FK_CTCB_Combo FOREIGN KEY (Ma_Com_Bo) REFERENCES COMBO(Ma_Com_Bo) ON DELETE CASCADE,
    CONSTRAINT FK_CTCB_BienThe FOREIGN KEY (Ma_Bien_The) REFERENCES BIEN_THE_SP(Ma_Bien_The) ON DELETE CASCADE
);
GO

-- 3. Bảng lưu lịch sử Combo khi đặt hàng
CREATE TABLE CHI_TIET_COMBO_DONHANG (
    Ma_Don_Hang VARCHAR(10) NOT NULL,
    Ma_Com_Bo VARCHAR(7) NOT NULL,
    Ma_Bien_The_Goc VARCHAR(12) NOT NULL,           -- Khớp độ dài 12 ký tự của BIEN_THE_SP
    Ten_San_Pham_Goc NVARCHAR(250) NOT NULL,
    Ten_Bien_The_Goc NVARCHAR(250) NOT NULL,
    So_Luong_Trong_Combo INT NOT NULL CHECK (So_Luong_Trong_Combo >= 1),
    PRIMARY KEY (Ma_Don_Hang, Ma_Com_Bo, Ma_Bien_The_Goc),
    CONSTRAINT FK_ChiTietComboDH_DonHang FOREIGN KEY (Ma_Don_Hang) REFERENCES DON_HANG(Ma_Don_Hang) ON DELETE CASCADE,
    CONSTRAINT FK_ChiTietComboDH_ComBo FOREIGN KEY (Ma_Com_Bo) REFERENCES COMBO(Ma_Com_Bo)
);
GO

-- SỬA CẤU TRÚC BẢNG GIO_HANG
-- Gỡ bỏ khóa ngoại trỏ cứng về BIEN_THE_SP
ALTER TABLE GIO_HANG DROP CONSTRAINT FK_GioHang_BienThe;
-- Đổi tên cột Ma_Bien_The -> Ma_Doi_Tuong
EXEC sp_rename 'GIO_HANG.Ma_Bien_The', 'Ma_Doi_Tuong', 'COLUMN';

-- Bổ sung thêm cột Phân loại (Chỉ cho phép nhận 'BIEN_THE' hoặc 'COMBO')
ALTER TABLE GIO_HANG 
ADD Loai_Doi_Tuong VARCHAR(10) NOT NULL DEFAULT 'BIEN_THE' 
    CHECK (Loai_Doi_Tuong IN ('BIEN_THE', 'COMBO'));
GO

--SỬA CẤU TRÚC BẢNG CHI_TIET_DON_HANG
-- Gỡ bỏ khóa ngoại trỏ cứng về BIEN_THE_SP
ALTER TABLE CHI_TIET_DON_HANG DROP CONSTRAINT FK_ChiTietDH_BienThe;

-- Đổi tên cột Ma_Bien_The -> Ma_Doi_Tuong
EXEC sp_rename 'CHI_TIET_DON_HANG.Ma_Bien_The', 'Ma_Doi_Tuong', 'COLUMN';

-- Bổ sung cột Phân loại
ALTER TABLE CHI_TIET_DON_HANG 
ADD Loai_Doi_Tuong VARCHAR(10) NOT NULL DEFAULT 'BIEN_THE' 
    CHECK (Loai_Doi_Tuong IN ('BIEN_THE', 'COMBO'));
GO

--SỬA CẤU TRÚC BẢNG CTKM_SAN_PHAM
-- 1. Gỡ bỏ khóa ngoại cũ trỏ về SAN_PHAM
ALTER TABLE CTKM_SAN_PHAM DROP CONSTRAINT FK_KM_SP_SanPham;
GO

-- 2. Đổi tên cột Ma_San_Pham -> Ma_Doi_Tuong
EXEC sp_rename 'CTKM_SAN_PHAM.Ma_San_Pham', 'Ma_Doi_Tuong', 'COLUMN';
GO

-- 3. Bổ sung cột Loai_Doi_Tuong (mặc định là SAN_PHAM, cho phép thêm COMBO)
ALTER TABLE CTKM_SAN_PHAM 
ADD Loai_Doi_Tuong VARCHAR(10) NOT NULL DEFAULT 'BIEN_THE' 
    CHECK (Loai_Doi_Tuong IN ('BIEN_THE', 'COMBO'));
GO



DECLARE @pkName NVARCHAR(200);
SELECT @pkName = name 
FROM sys.key_constraints 
WHERE parent_object_id = OBJECT_ID('CTKM_SAN_PHAM') AND type = 'PK';

IF @pkName IS NOT NULL
    EXEC('ALTER TABLE CTKM_SAN_PHAM DROP CONSTRAINT ' + @pkName);
GO

-- 2. Đổi kiểu dữ liệu của cột Ma_Doi_Tuong sang VARCHAR(12) NOT NULL
ALTER TABLE CTKM_SAN_PHAM 
ALTER COLUMN Ma_Doi_Tuong VARCHAR(12) NOT NULL;
GO

-- 3. Tạo lại Khóa chính bao gồm 2 cột (Ma_CTKM, Ma_Doi_Tuong)
ALTER TABLE CTKM_SAN_PHAM 
ADD CONSTRAINT PK_CTKM_SAN_PHAM PRIMARY KEY (Ma_CTKM, Ma_Doi_Tuong);
GO
ALTER TABLE BIEN_THE_SP
ADD SKU VARCHAR(50) NULL;
GO
ALTER TABLE DON_HANG
ADD Ma_Giao_Dich_VNP VARCHAR(50) NULL,      -- Lưu vnp_TransactionNo từ VNPay
    Ma_Ngan_Hang VARCHAR(20) NULL,          -- Lưu vnp_BankCode (NCB, VCB, VIETINBANK...)
    Ngay_Thanh_Toan DATETIME NULL,          -- Thời điểm giao dịch thành công (vnp_PayDate)
    Trang_Thai_Thanh_Toan VARCHAR(20) NOT NULL DEFAULT 'CHUA_THANH_TOAN'; -- CHUA_THANH_TOAN, DA_THANH_TOAN, THAT_BAI
GO

ALTER PROCEDURE sp_AutoCancelExpiredVNPayOrders
AS
BEGIN
    SET NOCOUNT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        -- 1. Bảng tạm chứa danh sách đơn hàng quá hạn (> 30 phút)
        CREATE TABLE #ExpiredOrders (
            Ma_Don_Hang VARCHAR(10) PRIMARY KEY,
            OrderIndex INT IDENTITY(1, 1) -- Đánh số thứ tự 1, 2, 3... cho các đơn hết hạn
        );

        INSERT INTO #ExpiredOrders (Ma_Don_Hang)
        SELECT Ma_Don_Hang
        FROM DON_HANG WITH (UPDLOCK, ROWLOCK)
        WHERE Ma_PTTT = 'PTTT03'
          AND Trang_Thai_Thanh_Toan = 'CHUA_THANH_TOAN'
          AND Ma_TTDH IN ('TTDH01', 'TTDH06') -- Quét cả đơn vừa tạo và đơn chờ thanh toán lại
          AND DATEDIFF(MINUTE, Ngay_Dat, GETDATE()) >= 7;

        -- Nếu không có đơn hàng nào hết hạn thì thoát
        IF NOT EXISTS (SELECT 1 FROM #ExpiredOrders)
        BEGIN
            COMMIT TRANSACTION;
            DROP TABLE #ExpiredOrders;
            RETURN;
        END

        -- 2. Hoàn lại kho cho BIẾN THỂ LẺ (BIEN_THE)
        UPDATE bt
        SET bt.So_Luong_Kho = bt.So_Luong_Kho + ct.So_Luong_Mua
        FROM BIEN_THE_SP bt
        INNER JOIN CHI_TIET_DON_HANG ct ON bt.Ma_Bien_The = ct.Ma_Doi_Tuong
        INNER JOIN #ExpiredOrders exp ON ct.Ma_Don_Hang = exp.Ma_Don_Hang
        WHERE ct.Loai_Doi_Tuong = 'BIEN_THE';

        -- 3. Hoàn lại kho cho COMBO
        UPDATE bt
        SET bt.So_Luong_Kho = bt.So_Luong_Kho + (cb_dh.So_Luong_Trong_Combo * ct.So_Luong_Mua)
        FROM BIEN_THE_SP bt
        INNER JOIN CHI_TIET_COMBO_DONHANG cb_dh ON bt.Ma_Bien_The = cb_dh.Ma_Bien_The_Goc
        INNER JOIN CHI_TIET_DON_HANG ct ON cb_dh.Ma_Don_Hang = ct.Ma_Don_Hang AND cb_dh.Ma_Com_Bo = ct.Ma_Doi_Tuong
        INNER JOIN #ExpiredOrders exp ON ct.Ma_Don_Hang = exp.Ma_Don_Hang
        WHERE ct.Loai_Doi_Tuong = 'COMBO';

        -- 4. TÌM SỐ THỨ TỰ LỚN NHẤT HIỆN TẠI CỦA BẢNG LICH_SU_DON_HANG
        DECLARE @MaxNumber BIGINT = 0;

        SELECT @MaxNumber = ISNULL(
            MAX(CAST(SUBSTRING(Ma_LSDH, 3, 8) AS BIGINT)), 
            0
        )
        FROM LICH_SU_DON_HANG WITH (UPDLOCK, HOLDLOCK);

        -- 5. THÊM LỊCH SỬ ĐƠN HÀNG VỚI MÃ TĂNG DẦN (Dạng LS00000001, LS00000002...)
        INSERT INTO LICH_SU_DON_HANG (Ma_LSDH, Ghi_Chu, Thoi_Gian, Ma_Don_Hang, Ma_Quan_Tri, Ma_TTDH)
        SELECT 
            'LS' + RIGHT('00000000' + CAST((@MaxNumber + exp.OrderIndex) AS VARCHAR(8)), 8),
            N'Hệ thống tự động hủy đơn do quá hạn thanh toán VNPay 30 phút (Đã hoàn kho)',
            GETDATE(),
            exp.Ma_Don_Hang,
            'QT00001', -- Mã Quản trị / Hệ thống mặc định
            'TTDH05'   -- Trạng thái Đã hủy
        FROM #ExpiredOrders exp;

        -- 6. Cập nhật trạng thái đơn hàng sang TTDH05 (Đã hủy)
        UPDATE dh
        SET dh.Ma_TTDH = 'TTDH05',
            dh.Ghi_Chu = ISNULL(dh.Ghi_Chu + N' | ', N'') + N'[Hệ thống tự hủy do quá 30p chưa thanh toán VNPay]'
        FROM DON_HANG dh
        INNER JOIN #ExpiredOrders exp ON dh.Ma_Don_Hang = exp.Ma_Don_Hang;

        COMMIT TRANSACTION;
        DROP TABLE #ExpiredOrders;

    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        IF OBJECT_ID('tempdb..#ExpiredOrders') IS NOT NULL
            DROP TABLE #ExpiredOrders;

        THROW;
    END CATCH
END;
GO