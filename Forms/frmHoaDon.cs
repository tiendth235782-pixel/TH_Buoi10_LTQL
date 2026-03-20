using ClosedXML.Excel;
using QuanLyBanHang.Data;
using QuanLyBanHang.Reports;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace QuanLyBanHang.Forms
{
    public partial class frmHoaDon : Form
    {
        QLBHDbContext context = new QLBHDbContext();
        int id;
        public frmHoaDon()
        {
            InitializeComponent();
        }

        private void dataGridView_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            //QLBHDbContext context = new QLBHDbContext(); // Khởi tạo biến ngữ cảnh CSDL
            //int id;
        }

        private void frmHoaDon_Load(object? sender, EventArgs? e)
        {
            dataGridView.AutoGenerateColumns = false;
            List<DanhSachHoaDon> hd = new List<DanhSachHoaDon>();
            hd = context.HoaDon.Select(r => new DanhSachHoaDon
            {
                ID = r.ID,
                NhanVienID = r.NhanVienID,
                HoVaTenNhanVien = r.NhanVien.HoVaTen,
                KhachHangID = r.KhachHangID,
                HoVaTenKhachHang = r.KhachHang.HoVaTen,
                NgayLap = r.NgayLap,
                GhiChuHoaDon = r.GhiChuHoaDon,
                TongTienHoaDon = (double?)r.HoaDon_ChiTiet.Sum(ct => (decimal)ct.SoLuongBan * ct.DonGiaBan),
                XemChiTiet = "Xem chi tiết"
            }).ToList();
            dataGridView.DataSource = hd;
        }

        private void btnLapHoaDon_Click(object sender, EventArgs e)
        {
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet())
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet(id))
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if (dataGridView.CurrentRow == null)
            {
                MessageBox.Show("Vui lòng chọn hóa đơn cần xóa!");
                return;
            }

            int id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value);

            DialogResult result = MessageBox.Show(
                "Bạn có chắc muốn xóa hóa đơn này?",
                "Xác nhận xóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result == DialogResult.Yes)
            {
                using (QLBHDbContext context = new QLBHDbContext())
                {
                    var hoaDon = context.HoaDon.Find(id);

                    if (hoaDon != null)
                    {
                        //  Xóa chi tiết trước
                        var chiTiet = context.HoaDon_ChiTiet
                                             .Where(x => x.HoaDonID == id)
                                             .ToList();

                        context.HoaDon_ChiTiet.RemoveRange(chiTiet);

                        //  Xóa hóa đơn
                        context.HoaDon.Remove(hoaDon);

                        context.SaveChanges();

                        MessageBox.Show("Xóa thành công!");

                        frmHoaDon_Load(null, null); // load lại danh sách
                    }
                    else
                    {
                        MessageBox.Show("Không tìm thấy hóa đơn!");
                    }
                }
            }

        }

        private void btnNhap_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Nhập dữ liệu từ Excel";
            openFileDialog.Filter = "Excel (*.xls;*.xlsx)|*.xls;*.xlsx";

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (XLWorkbook workbook = new XLWorkbook(openFileDialog.FileName))
                    {
                        // =========================
                        // SHEET 1: HoaDon
                        // =========================
                        IXLWorksheet wsHoaDon = workbook.Worksheet("HoaDon");

                        bool firstRow = true;
                        string readRange = "1:1";

                        foreach (IXLRow row in wsHoaDon.RowsUsed())
                        {
                            if (firstRow)
                            {
                                readRange = "1:" + row.LastCellUsed().Address.ColumnNumber;
                                firstRow = false;
                            }
                            else
                            {
                                HoaDon hd = new HoaDon();

                                hd.KhachHangID = int.Parse(row.Cell(1).Value.ToString());
                                hd.NhanVienID = int.Parse(row.Cell(2).Value.ToString());
                                hd.NgayLap = DateTime.Parse(row.Cell(3).Value.ToString());

                                context.HoaDon.Add(hd);
                            }
                        }

                        context.SaveChanges();


                        // =========================
                        // SHEET 2: HoaDon_ChiTiet
                        // =========================
                        IXLWorksheet wsCT = workbook.Worksheet("HoaDon_ChiTiet");

                        firstRow = true;

                        foreach (IXLRow row in wsCT.RowsUsed())
                        {
                            if (firstRow)
                            {
                                firstRow = false;
                            }
                            else
                            {
                                HoaDon_ChiTiet ct = new HoaDon_ChiTiet();

                                ct.HoaDonID = int.Parse(row.Cell(1).Value.ToString());
                                ct.SanPhamID = int.Parse(row.Cell(2).Value.ToString());
                                ct.SoLuongBan = (short)int.Parse(row.Cell(3).Value.ToString());
                                ct.DonGiaBan = (int)decimal.Parse(row.Cell(4).Value.ToString());

                                context.HoaDon_ChiTiet.Add(ct);
                            }
                        }

                        context.SaveChanges();

                        MessageBox.Show("Nhập dữ liệu thành công!", "Thông báo");
                        frmHoaDon_Load(sender, e);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        private void btnXuat_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Title = "Xuất dữ liệu ra tập tin Excel";
            saveFileDialog.Filter = "Tập tin Excel|*.xls;*.xlsx";

            saveFileDialog.FileName = "HoaDon_" + DateTime.Now.ToShortDateString().Replace("/", "_") + ".xlsx";

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // =========================
                    // TABLE HÓA ĐƠN
                    // =========================
                    DataTable tableHoaDon = new DataTable();

                    tableHoaDon.Columns.AddRange(new DataColumn[]
                    {
                new DataColumn("ID", typeof(int)),
                new DataColumn("KhachHangID", typeof(int)),
                new DataColumn("NhanVienID", typeof(int)),
                new DataColumn("NgayLap", typeof(DateTime))
                    });

                    var hoaDon = context.HoaDon.ToList();

                    if (hoaDon != null)
                    {
                        foreach (var hd in hoaDon)
                        {
                            tableHoaDon.Rows.Add(
                                hd.ID,
                                hd.KhachHangID,
                                hd.NhanVienID,
                                hd.NgayLap
                            );
                        }
                    }


                    // =========================
                    // TABLE HÓA ĐƠN CHI TIẾT
                    // =========================
                    DataTable tableChiTiet = new DataTable();

                    tableChiTiet.Columns.AddRange(new DataColumn[]
                    {
                new DataColumn("HoaDonID", typeof(int)),
                new DataColumn("SanPhamID", typeof(int)),
                new DataColumn("SoLuong", typeof(int)),
                new DataColumn("DonGia", typeof(decimal))
                    });

                    var chiTiet = context.HoaDon_ChiTiet.ToList();

                    if (chiTiet != null)
                    {
                        foreach (var ct in chiTiet)
                        {
                            tableChiTiet.Rows.Add(
                                ct.HoaDonID,
                                ct.SanPhamID,
                                ct.SoLuongBan,
                                ct.DonGiaBan
                            );
                        }
                    }


                    // =========================
                    // XUẤT EXCEL
                    // =========================
                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var sheet1 = wb.Worksheets.Add(tableHoaDon, "HoaDon");
                        sheet1.Columns().AdjustToContents();

                        var sheet2 = wb.Worksheets.Add(tableChiTiet, "HoaDon_ChiTiet");
                        sheet2.Columns().AdjustToContents();

                        wb.SaveAs(saveFileDialog.FileName);

                        MessageBox.Show("Xuất Excel thành công!", "Thông báo");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        private void btnInHoaDon_Click(object sender, EventArgs e)
        {
            id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
            using (frmInHoaDon inHoaDon = new frmInHoaDon(id))
            {
                inHoaDon.ShowDialog();
            }
        }
    }
}
