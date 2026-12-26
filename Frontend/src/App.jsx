
import { useEffect, useMemo, useState } from "react";
import {
  Activity, CalendarDays, Clock3, LayoutDashboard, LogOut,
  Menu, RefreshCw, Search, Users, AlertCircle, ArrowUpRight,
  UserCheck, Plus, X, Mail, BriefcaseBusiness, CalendarCheck,
  ShieldCheck, ChevronDown, CircleCheck, UserRound, Filter,
  TrendingUp, Building2, BarChart3, Check, XCircle, FileText, Download, 
  Eye, Pencil, KeyRound, UserX, UserRoundCheck
} from "lucide-react";
import { api, login, logout, getToken } from "./api";
import ExcelJS from "exceljs";


const navigation = [
  { id: "dashboard", label: "Genel Bakış", icon: LayoutDashboard },
  { id: "employees", label: "Personeller", icon: Users },
  { id: "attendance", label: "Devam Kayıtları", icon: Clock3 },
  { id: "leaves", label: "İzin Talepleri", icon: CalendarDays },
  { id: "reports", label: "Raporlar", icon: BarChart3 },
  { id: "holidays", label: "Resmî Tatiller", icon: CalendarDays },
  { id: "schedule", label: "Çalışma Takvimi", icon: CalendarCheck },
  { id: "attendanceWindow", label: "Giriş-Çıkış Ayarları", icon: Clock3 },
  { id: "settings", label: "Şirket Ayarları", icon: Building2 }
];


const pageTitles = {
  dashboard: "Genel Bakış",
  employees: "Personeller",
  attendance: "Devam Kayıtları",
  leaves: "İzin Talepleri",
  reports: "Raporlar",

holidays: "Resmî Tatiller",
schedule: "Çalışma Takvimi",
attendanceWindow: "Giriş-Çıkış Ayarları",
settings: "Şirket Ayarları"

};

function getRows(value) {
  if (Array.isArray(value)) return value;
  if (Array.isArray(value?.items)) return value.items;
  if (Array.isArray(value?.data)) return value.data;
  if (Array.isArray(value?.data?.items)) return value.data.items;
  return [];
}

function getRoleFromToken() {
  const token = getToken();
  if (!token) return null;

  try {
    const payload = token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/");
    const decoded = JSON.parse(decodeURIComponent(
      atob(payload).split("").map(char =>
        `%${char.charCodeAt(0).toString(16).padStart(2, "0")}`
      ).join("")
    ));

    const role =
      decoded.role ??
      decoded.roles ??
      decoded["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"] ??
      decoded["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/role"];

    return Array.isArray(role) ? role[0] : role ?? null;
  } catch {
    return null;
  }
}

function getName(person) {
  const employee = person.employee ?? person.Employee ?? person;
  return [
    employee.firstName ?? employee.FirstName,
    employee.lastName ?? employee.LastName
  ].filter(Boolean).join(" ") ||
    employee.fullName || employee.FullName ||
    employee.name || employee.Name ||
    "İsimsiz Personel";
}

function getInitials(name) {
  return name.split(" ")
    .filter(Boolean)
    .slice(0, 2)
    .map(part => part[0])
    .join("")
    .toUpperCase();
}

function formatDate(value) {
  if (!value) return "—";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return String(value);
  return date.toLocaleDateString("tr-TR");
}

function statusInfo(value) {
  const v = String(value ?? "").toLowerCase();

  if (["approved", "onaylandı", "approvedleave", "1"].includes(v))
    return { label: "Onaylandı", type: "success" };

  if (["rejected", "reddedildi", "2"].includes(v))
    return { label: "Reddedildi", type: "danger" };

  if (["pending", "bekliyor", "beklemede", "0"].includes(v))
    return { label: "Bekliyor", type: "warning" };

  if (["present", "geldi", "checkedin"].includes(v))
    return { label: "Geldi", type: "success" };

  if (["absent", "gelmedi"].includes(v))
    return { label: "Gelmedi", type: "danger" };

  if (["cancelled", "iptal", "3"].includes(v))
    return { label: "İptal", type: "info" };

  return { label: value || "—", type: "info" };
}



function Login({ onLogin }) {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [selectedRole, setSelectedRole] = useState("admin");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  async function submit(e) {
    e.preventDefault();
    setLoading(true);
    setError("");

    try {
      await onLogin({ email, password }, selectedRole);
    } catch (err) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  return (
    <main className="auth-screen">
      <section className="auth-showcase">
        <div className="auth-showcase-top">
          <div className="auth-logo">A</div>
          <div>
            <b>Attendance</b>
            <span>MANAGEMENT SYSTEM</span>
          </div>
        </div>

        <div className="auth-showcase-content">
          <span className="auth-overline">SMART WORKFORCE MANAGEMENT</span>
          <h1>
            İş gücünüzü
            <br />
            <span>tek merkezden</span>
            <br />
            yönetin.
          </h1>
          <p>
            Devam, personel ve izin süreçlerinizi
            güvenli ve kolay bir şekilde takip edin.
          </p>

          <div className="auth-feature-list">
            <div>
              <span className="auth-feature-icon"><ShieldCheck size={19} /></span>
              <span>
                <b>Güvenli erişim</b>
                <small>Rol bazlı kullanıcı girişi</small>
              </span>
            </div>
            <div>
              <span className="auth-feature-icon"><Users size={19} /></span>
              <span>
                <b>Kolay yönetim</b>
                <small>Tüm süreçler tek platformda</small>
              </span>
            </div>
          </div>
        </div>

        <div className="auth-showcase-bottom">
          <span className="auth-live-dot" />
          Güvenli çalışma alanı
          <span>© 2026 Attendance System</span>
        </div>

        <div className="auth-orbit auth-orbit-one" />
        <div className="auth-orbit auth-orbit-two" />
        <div className="auth-glow" />
      </section>

      <section className="auth-form-side">
        <form className="auth-form-card" onSubmit={submit}>
          <div className="auth-mobile-brand">
            <div className="auth-logo">A</div>
            <div>
              <b>Attendance</b>
              <span>MANAGEMENT SYSTEM</span>
            </div>
          </div>

          <div className="auth-heading">
            <span className="auth-overline">HOŞ GELDİNİZ</span>
            <h2>Hesabınıza giriş yapın</h2>
            <p>Devam etmek için kullanıcı türünüzü seçin.</p>
          </div>

          <div className="auth-role-label">GİRİŞ TÜRÜ</div>

          <div className="auth-role-options">
            <button
              type="button"
              className={`auth-role ${selectedRole === "admin" ? "active" : ""}`}
              aria-pressed={selectedRole === "admin"}
              onClick={() => setSelectedRole("admin")}
            >
              <ShieldCheck size={23} />
              <span>
                <b>Admin</b>
                <small>Yönetici paneli</small>
              </span>
              <span className="auth-role-check">
                {selectedRole === "admin" ? "✓" : ""}
              </span>
            </button>

            <button
              type="button"
              className={`auth-role ${selectedRole === "employee" ? "active" : ""}`}
              aria-pressed={selectedRole === "employee"}
              onClick={() => setSelectedRole("employee")}
            >
              <UserRound size={23} />
              <span>
                <b>Personel</b>
                <small>Personel paneli</small>
              </span>
              <span className="auth-role-check">
                {selectedRole === "employee" ? "✓" : ""}
              </span>
            </button>
          </div>

          <label className="auth-field-label" htmlFor="auth-email">
            E-posta adresi
          </label>
          <div className="auth-input-wrap">
            <Mail size={19} />
            <input
              id="auth-email"
              type="email"
              placeholder="ornek@firma.com"
              value={email}
              onChange={e => setEmail(e.target.value)}
              autoComplete="username"
              required
            />
          </div>

          <label className="auth-field-label" htmlFor="auth-password">
            Şifre
          </label>
          <div className="auth-input-wrap">
            <ShieldCheck size={19} />
            <input
              id="auth-password"
              type={showPassword ? "text" : "password"}
              placeholder="Şifrenizi girin"
              value={password}
              onChange={e => setPassword(e.target.value)}
              autoComplete="current-password"
              required
            />
            <button
              type="button"
              className="auth-password-toggle"
              onClick={() => setShowPassword(!showPassword)}
            >
              {showPassword ? "Gizle" : "Göster"}
            </button>
          </div>

          {error && (
            <div className="form-error">
              <AlertCircle size={16} />
              {error}
            </div>
          )}

          <button className="auth-submit" disabled={loading}>
            {loading ? "Giriş yapılıyor..." : "Giriş Yap"}
            {!loading && <ArrowUpRight size={19} />}
          </button>

          <div className="auth-secure-note">
            <ShieldCheck size={16} />
            Hesabınız güvenli bağlantı ile korunmaktadır.
          </div>
        </form>
      </section>
    </main>
  );
}



function StatCard({ icon: Icon, label, value, note, tone }) {
  return (
    <div className="stat-card">
      <div className={`stat-symbol ${tone}`}><Icon size={21} /></div>
      <div className="stat-label">{label}</div>
      <div className="stat-value">{value}</div>
      <div className="stat-note">{note}</div>
    </div>
  );
}

function Panel({ title, subtitle, action, children, className = "" }) {
  return (
    <section className={`panel ${className}`}>
      <div className="panel-header">
        <div>
          <h3>{title}</h3>
          {subtitle && <p>{subtitle}</p>}
        </div>
        {action}
      </div>
      {children}
    </section>
  );
}

function EmptyState({ title = "Henüz kayıt bulunmuyor", detail = "Kayıtlar burada görüntülenecek." }) {
  return (
    <div className="empty-state">
      <div className="empty-icon"><Activity size={25} /></div>
      <b>{title}</b>
      <span>{detail}</span>
    </div>
  );
}


function EmployeeTable({
  employees,
  compact = false,
  onView,
  onEdit,
  onDeactivate,
  onReactivate,
  onResetPassword
}) {
  if (!employees.length) return <EmptyState title="Personel bulunamadı" />;

  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>PERSONEL</th>
            <th>SİCİL NO</th>
            <th>İŞE BAŞLAMA</th>
            <th>GÜNLÜK SAAT</th>
            <th>YILLIK İZİN</th>
            <th>DURUM</th>
            {!compact && <th>İŞLEMLER</th>}
          </tr>
        </thead>
        <tbody>
          {employees.map((person, index) => {
            const id = person.id ?? person.Id;
            const name = getName(person);
            const active = (person.isActive ?? person.IsActive) !== false;

            return (
              <tr key={id ?? index}>
                <td>
                  <div className="employee-cell">
                    <div className="employee-avatar">{getInitials(name)}</div>
                    <div>
                      <b>{name}</b>
                      <small>{person.email ?? person.Email ?? "Personel"}</small>
                    </div>
                  </div>
                </td>
                <td>
                  <span className="code-text">
                    {person.code ?? person.employeeCode ?? person.EmployeeCode ?? "—"}
                  </span>
                </td>
                <td>{formatDate(person.hireDate ?? person.HireDate)}</td>
                <td>{person.requiredHoursPerDay ?? person.RequiredHoursPerDay ?? "—"} saat</td>
                <td>{person.annualVacationDays ?? person.AnnualVacationDays ?? "—"} gün</td>
                <td>
                  <span className={`status-pill ${active ? "success" : "danger"}`}>
                    <i />{active ? "Aktif" : "Pasif"}
                  </span>
                </td>

                {!compact && (
                  <td>
                    <div className="employee-actions">
                      <button type="button" className="icon-button"
                        title="Detayları görüntüle" onClick={() => onView(id)}>
                        <Eye size={16} />
                      </button>

                      <button type="button" className="icon-button"
                        title="Personeli düzenle" onClick={() => onEdit(person)}>
                        <Pencil size={16} />
                      </button>

                      <button type="button" className="icon-button"
                        title="Şifre sıfırla" onClick={() => onResetPassword(person)}>
                        <KeyRound size={16} />
                      </button>

                      {active ? (
                        <button type="button" className="icon-button danger-action"
                          title="Personeli pasifleştir"
                          onClick={() => onDeactivate(person)}>
                          <UserX size={16} />
                        </button>
                      ) : (
                        <button type="button" className="icon-button success-action"
                          title="Personeli aktifleştir"
                          onClick={() => onReactivate(person)}>
                          <UserRoundCheck size={16} />
                        </button>
                      )}
                    </div>
                  </td>
                )}
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}


function GenericTable({ data, kind, employees = [], onApprove, onReject, busyId = null, onEditAttendance }) {
  if (!data.length) {
    return <EmptyState
      title={kind === "attendance" ? "Devam kaydı bulunmuyor" : "İzin talebi bulunmuyor"}
      detail="Seçili filtrelere uygun kayıt bulunamadı."
    />;
  }

  const employeeById = new Map(employees.map(person => [Number(person.id), person]));
  const employeeLabel = item => {
    const id = Number(item.employeeId ?? item.EmployeeId);
    const person = employeeById.get(id);
    return person ? `${getName(person)} (${person.code || person.employeeCode || person.EmployeeCode || "—"})` : `Personel #${id || "—"}`;
  };
  const leaveType = value => {
    const v = String(value ?? "").toLowerCase();
    if (v === "0" || v === "vacation") return "Yıllık izin";
    if (v === "1" || v === "sick") return "Hastalık izni";
    if (v === "2" || v === "unpaid") return "Ücretsiz izin";
    return value ?? "—";
  };

  if (kind === "attendance") {
    return (
      <div className="table-scroll">
        <table>
          <thead><tr>
            <th>PERSONEL</th><th>TARİH</th><th>GİRİŞ</th><th>ÇIKIŞ</th><th>KAYNAK</th><th>NOT</th><th>DURUM</th><th>İŞLEM</th>
          </tr></thead>
          <tbody>
            {data.map((item, index) => {
              const checkIn = item.checkInAtUtc ?? item.CheckInAtUtc;
              const checkOut = item.checkOutAtUtc ?? item.CheckOutAtUtc;
              const source = item.source ?? item.Source;
              const sourceText = String(source ?? "").toLowerCase() === "1" || String(source).toLowerCase() === "admincorrection"
                ? "Yönetici düzeltmesi" : "Personel";
              const state = checkOut ? { label: "Tamamlandı", type: "success" }
                : checkIn ? { label: "Çıkış bekleniyor", type: "warning" }
                : { label: "Eksik kayıt", type: "danger" };
              return <tr key={item.id ?? item.Id ?? index}>
                <td><b className="table-person-name">{employeeLabel(item)}</b></td>
                <td>{formatDate(item.attendanceDate ?? item.AttendanceDate)}</td>
                <td>{formatDateTime(item.checkInAtUtc ?? item.CheckInAtUtc)}</td>
                <td>{formatDateTime(item.checkOutAtUtc ?? item.CheckOutAtUtc)}</td>
                <td>{sourceText}</td>
                <td className="notes-cell">{item.notes ?? item.Notes ?? "—"}</td>
                <td><span className={`status-pill ${state.type}`}><i />{state.label}</span></td>
                <td><button type="button" className="outline-button attendance-edit-button" onClick={() => onEditAttendance?.(item)}><Pencil size={14}/> Düzenle</button></td>
              </tr>;
            })}
          </tbody>
        </table>
      </div>
    );
  }

  return (
    <div className="table-scroll">
      <table>
        <thead><tr>
          <th>PERSONEL</th><th>İZİN TÜRÜ</th><th>BAŞLANGIÇ</th><th>BİTİŞ</th><th>GEREKÇE</th><th>DURUM</th><th>İŞLEM</th>
        </tr></thead>
        <tbody>
          {data.map((item, index) => {
            const id = item.id ?? item.Id;
            const rawStatus = item.status ?? item.Status;
            const current = statusInfo(rawStatus);
            const pending = String(rawStatus).toLowerCase() === "pending" || String(rawStatus) === "0";
            return <tr key={id ?? index}>
              <td><b className="table-person-name">{employeeLabel(item)}</b></td>
              <td>{leaveType(item.type ?? item.Type)}</td>
              <td>{formatDate(item.startDate ?? item.StartDate)}</td>
              <td>{formatDate(item.endDate ?? item.EndDate)}</td>
              <td className="notes-cell" title={item.reason ?? item.Reason ?? ""}>{item.reason ?? item.Reason ?? "—"}</td>
              <td><span className={`status-pill ${current.type}`}><i />{current.label}</span></td>
              <td>
                {pending ? <div className="leave-actions">
                  <button className="approve-button" disabled={busyId === id} onClick={() => onApprove(id)} title="İzin talebini onayla"><Check size={15}/> Onayla</button>
                  <button className="reject-button" disabled={busyId === id} onClick={() => onReject(id)} title="İzin talebini reddet"><XCircle size={15}/> Reddet</button>
                </div> : <span className="muted-dash">—</span>}
              </td>
            </tr>;
          })}
        </tbody>
      </table>
    </div>
  );
}

function parseUtcDateTime(value) {
  if (!value) return null;

  // SQL Server DateTime değerleri API yanıtında bazen saat dilimi eki
  // olmadan gelebilir. Bu alanlar UTC olduğundan eksik eki Z ile tamamla.
  const text = String(value);
  const hasTimeZone = /(?:Z|[+-]\\d{2}:?\\d{2})$/i.test(text);
  const date = new Date(hasTimeZone ? text : `${text}Z`);

  return Number.isNaN(date.getTime()) ? null : date;
}

function formatDateTime(value) {
  if (!value) return "—";
  const date = parseUtcDateTime(value);
  if (!date) return String(value);

  return date.toLocaleString("tr-TR", {
    dateStyle: "short",
    timeStyle: "short"
  });
}



function ReportTable({ result }) {
  const reportRows = Array.isArray(result)
    ? result
    : result?.items ?? result?.rows ?? result?.dailyRows
    ?? result?.data?.items ?? result?.data?.rows
    ?? result?.data?.dailyRows ?? [];

    const summaries = result?.summaries ?? result?.data?.summaries ?? [];

const totals = summaries.reduce(
  (acc, item) => ({
    workedHours: acc.workedHours + (Number(item.totalWorkedHours) || 0),
    requiredHours: acc.requiredHours + (Number(item.totalRequiredHours) || 0),
    overtime: acc.overtime + (Number(item.totalOvertime) || 0),
    absentDays: acc.absentDays + (Number(item.absentDays) || 0),
    lateDays: acc.lateDays + (Number(item.lateDays) || 0),
    onLeaveDays: acc.onLeaveDays + (Number(item.onLeaveDays) || 0)
  }),
  {
    workedHours: 0,
    requiredHours: 0,
    overtime: 0,
    absentDays: 0,
    lateDays: 0,
    onLeaveDays: 0
  }
);
  if (!reportRows.length) {
    return (
      <EmptyState
        title="Rapor sonucu bulunamadı"
        detail="Seçilen tarih aralığında gösterilecek kayıt yok."
      />
    );
  }

  const dayTypes = {
    0: "Çalışma günü",
    1: "Hafta sonu",
    2: "Resmî tatil"
  };

  const dayStatuses = {
    0: "Bekleniyor",
    1: "Tamamlandı",
    2: "Devamsız",
    5: "Tatil"
  };

  const labels = {
    date: "Tarih",
    attendanceDate: "Tarih",
    employeeCode: "Sicil No",
    code: "Sicil No",
    employeeName: "Personel",
    name: "Personel",
    dayType: "Gün türü",
    dayStatus: "Durum",
    workedHours: "Çalışılan saat",
    requiredHours: "Gerekli saat",
    lateMinutes: "Geç kalma (dk)",
    earlyLeaveMinutes: "Erken çıkış (dk)",
    overtime: "Fazla mesai",
    overtimeHours: "Fazla mesai",
    reason: "Eksik kayıt nedeni",
    checkIn: "Giriş",
    checkOut: "Çıkış"
  };

  const keys = Object.keys(reportRows[0]).filter(key => {
    const value = reportRows[0][key];
    return value === null || typeof value !== "object";
  });

  function cellValue(row, key) {
    const value = row[key];

    if (value === null || value === undefined || value === "") {
      return "—";
    }

    const normalizedKey = key.toLowerCase();

    if (normalizedKey.includes("daytype")) {
      return dayTypes[value] ?? value;
    }

    if (normalizedKey.includes("daystatus")) {
      return dayStatuses[value] ?? value;
    }

    if (normalizedKey.includes("date")) {
      return formatDate(value);
    }

    if (normalizedKey.includes("checkin") ||
        normalizedKey.includes("checkout")) {
      return String(value);
    }

    return String(value);
  }

  async function exportExcel() {
    try {
      const workbook = new ExcelJS.Workbook();
      const worksheet = workbook.addWorksheet("Devam Raporu");

      worksheet.columns = keys.map(key => ({
        header: labels[key] || key,
        key,
        width: Math.max(16, Math.min((labels[key] || key).length + 8, 30))
      }));

      reportRows.forEach(row => {
        const excelRow = {};

        keys.forEach(key => {
          excelRow[key] = cellValue(row, key);
        });

        worksheet.addRow(excelRow);
      });

      const header = worksheet.getRow(1);
      header.height = 28;

      header.eachCell(cell => {
        cell.font = {
          bold: true,
          color: { argb: "FFFFFFFF" }
        };

        cell.fill = {
          type: "pattern",
          pattern: "solid",
          fgColor: { argb: "FF193B63" }
        };

        cell.alignment = {
          vertical: "middle",
          horizontal: "center"
        };
      });

      worksheet.views = [{ state: "frozen", ySplit: 1 }];

      worksheet.autoFilter = {
        from: "A1",
        to: `${worksheet.getColumn(keys.length).letter}1`
      };

      worksheet.eachRow((row, rowNumber) => {
        if (rowNumber > 1) {
          row.height = 23;

          row.eachCell(cell => {
            cell.alignment = {
              vertical: "middle",
              horizontal: "center"
            };
          });
        }
      });

      const buffer = await workbook.xlsx.writeBuffer();
      const blob = new Blob([buffer], {
        type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
      });

      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");

      link.href = url;
      link.download = `AttendanceSystem-Rapor-${new Date().toISOString().slice(0, 10)}.xlsx`;

      document.body.appendChild(link);
      link.click();
      link.remove();

      setTimeout(() => URL.revokeObjectURL(url), 1000);
    } catch (error) {
      console.error("Excel dışa aktarma hatası:", error);
      alert("Excel dosyası oluşturulamadı.");
    }
  }

  return (
  <>
    <div className="report-summary-grid">
      <div className="report-summary-card">
        <span>Çalışılan saat</span>
        <strong>{totals.workedHours} saat</strong>
      </div>

      <div className="report-summary-card">
        <span>Gerekli saat</span>
        <strong>{totals.requiredHours} saat</strong>
      </div>

      <div className="report-summary-card">
        <span>Fazla mesai</span>
        <strong>{totals.overtime} saat</strong>
      </div>

      <div className="report-summary-card">
        <span>Devamsız gün</span>
        <strong>{totals.absentDays}</strong>
      </div>

      <div className="report-summary-card">
        <span>Geç kalınan gün</span>
        <strong>{totals.lateDays}</strong>
      </div>

      <div className="report-summary-card">
        <span>İzinli gün</span>
        <strong>{totals.onLeaveDays}</strong>
      </div>
    </div>

    <div className="report-result">
      <div className="report-result-header">
        <span>{reportRows.length} rapor kaydı</span>

        <button
          type="button"
          className="primary-button"
          onClick={exportExcel}
        >
          <Download size={16} />
          Excel indir
        </button>
      </div>

      <div className="table-scroll">
        <table>
          <thead>
            <tr>
              {keys.map(key => (
                <th key={key}>{labels[key] || key}</th>
              ))}
            </tr>
          </thead>

          <tbody>
            {reportRows.map((row, index) => (
              <tr key={row.id ?? row.Id ?? index}>
                {keys.map(key => (
                  <td key={key}>{cellValue(row, key)}</td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
     </>
  );
}



function EmployeeModal({ onClose, onCreated }) {
  const [form, setForm] = useState({
    firstName: "",
    lastName: "",
    email: "",
    password: "",
    requiredHoursPerDay: "8",
    annualVacationDays: "20",
    hireDate: new Date().toISOString().slice(0, 10)
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  function change(e) {
    setForm({ ...form, [e.target.name]: e.target.value });
  }

  async function submit(e) {
    e.preventDefault();
    setError("");

    if (Number(form.requiredHoursPerDay) <= 0 ||
        Number(form.annualVacationDays) < 0) {
      setError("Çalışma saati ve izin günü değerlerini kontrol edin.");
      return;
    }

    setLoading(true);

    try {
      await api.createEmployee({
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        email: form.email.trim(),
        password: form.password,
        requiredHoursPerDay: Number(form.requiredHoursPerDay),
        annualVacationDays: Number(form.annualVacationDays),
        hireDate: `${form.hireDate}T00:00:00Z`
      });

      await onCreated();
      onClose();
    } catch (err) {
      setError(err.message || "Personel eklenemedi.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="modal-backdrop" onMouseDown={e => {
      if (e.target === e.currentTarget) onClose();
    }}>
      <section className="employee-modal">
        <div className="modal-header">
          <div>
            <span className="eyebrow">PERSONEL YÖNETİMİ</span>
            <h2>Yeni personel ekle</h2>
            <p>Personel bilgilerini doldurarak yeni kayıt oluşturun.</p>
          </div>
          <button className="icon-button" type="button" onClick={onClose}>
            <X size={20} />
          </button>
        </div>

        <form onSubmit={submit} autoComplete="off">
          <div className="form-section-title"><UserRound size={16} /> Kişisel bilgiler</div>
          <div className="form-grid">
            <div className="form-field">
              <label>Ad</label>
              <input name="firstName" value={form.firstName}
                onChange={change} placeholder="Ad" required />
            </div>
            <div className="form-field">
              <label>Soyad</label>
              <input name="lastName" value={form.lastName}
                onChange={change} placeholder="Soyad" required />
            </div>
            <div className="form-field full">
              <label>E-posta adresi</label>
              <input
  type="email"
  name="email"
  value={form.email}
  onChange={change}
  autoComplete="off"
  placeholder="personel@company.com"
  required
/>
            </div>
            <div className="form-field full">
              <label>Geçici şifre</label>
              <input
  type="password"
  name="password"
  value={form.password}
  onChange={change}
  autoComplete="new-password"
  placeholder="En az 6 karakter"
  minLength={6}
  required
/>
            </div>
          </div>

          <div className="form-section-title second"><BriefcaseBusiness size={16} /> İş bilgileri</div>
          <div className="form-grid three">
            <div className="form-field">
              <label>Günlük çalışma saati</label>
              <input type="number" name="requiredHoursPerDay"
                min="1" max="24" value={form.requiredHoursPerDay}
                onChange={change} required />
            </div>
            <div className="form-field">
              <label>Yıllık izin günü</label>
              <input type="number" name="annualVacationDays"
                min="0" value={form.annualVacationDays}
                onChange={change} required />
            </div>
            <div className="form-field">
              <label>İşe başlama tarihi</label>
              <input type="date" name="hireDate" value={form.hireDate}
                onChange={change} required />
            </div>
          </div>

          {error && <div className="form-error"><AlertCircle size={16} />{error}</div>}

          <div className="modal-actions">
            <button type="button" className="cancel-button" onClick={onClose}>Vazgeç</button>
            <button type="submit" className="primary-button" disabled={loading}>
              {loading ? "Kaydediliyor..." : <><Plus size={17} /> Personeli kaydet</>}
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}


function EmployeeDetailsModal({ employee, onClose, onSaved }) {
  const [year, setYear] = useState(String(new Date().getFullYear()));
  const [delta, setDelta] = useState("");
  const [reason, setReason] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  if (!employee) return null;

  const employeeId = employee.id ?? employee.Id;

  const fields = [
    ["Ad", employee.firstName ?? employee.FirstName],
    ["Soyad", employee.lastName ?? employee.LastName],
    ["E-posta", employee.email ?? employee.Email],
    ["Sicil numarası", employee.code ?? employee.Code],
    ["İşe başlama tarihi", formatDate(employee.hireDate ?? employee.HireDate)],
    ["Günlük çalışma saati", `${employee.requiredHoursPerDay ?? employee.RequiredHoursPerDay ?? "—"} saat`],
    ["Yıllık izin hakkı", `${employee.annualVacationDays ?? employee.AnnualVacationDays ?? "—"} gün`],
    ["Kalan yıllık izin", `${employee.remainingVacationDays ?? employee.RemainingVacationDays ?? "—"} gün`],
    ["Durum", (employee.isActive ?? employee.IsActive) ? "Aktif" : "Pasif"]
  ];

  async function submitAdjustment(e) {
    e.preventDefault();
    setError("");

    const numericYear = Number(year);
    const numericDelta = Number(delta);

    if (!Number.isInteger(numericYear) || numericYear < 2000 || numericYear > 2100) {
      setError("Geçerli bir yıl girin.");
      return;
    }

    if (!Number.isFinite(numericDelta) || numericDelta === 0) {
      setError("İzin gün farkı sıfırdan farklı olmalıdır.");
      return;
    }

    if (!reason.trim()) {
      setError("İşlem açıklaması zorunludur.");
      return;
    }

    setLoading(true);

    try {
      await api.adjustEmployeeLeaveBalance(employeeId, {
        year: numericYear,
        delta: numericDelta,
        reason: reason.trim()
      });

      await onSaved();
      onClose();
    } catch (err) {
      setError(err.message || "İzin bakiyesi güncellenemedi.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="modal-backdrop" onMouseDown={e => {
      if (e.target === e.currentTarget) onClose();
    }}>
      <section className="employee-modal">
        <div className="modal-header">
          <div>
            <span className="eyebrow">PERSONEL YÖNETİMİ</span>
            <h2>Personel detayları</h2>
            <p>{getName(employee)}</p>
          </div>
          <button className="icon-button" onClick={onClose}>
            <X size={20}/>
          </button>
        </div>

        <div className="employee-detail-grid">
          {fields.map(([label, value]) => (
            <div className="employee-detail-item" key={label}>
              <span>{label}</span>
              <b>{value || "—"}</b>
            </div>
          ))}
        </div>

        <div className="form-section-title second">
          <BriefcaseBusiness size={16} />
          Manuel izin bakiyesi düzenleme
        </div>

        <form onSubmit={submitAdjustment}>
          <div className="form-grid">
            <div className="form-field">
              <label>İşlem yılı</label>
              <input
                type="number"
                min="2000"
                max="2100"
                value={year}
                onChange={e => setYear(e.target.value)}
                required
              />
            </div>

            <div className="form-field">
              <label>Gün farkı (+ / -)</label>
              <input
                type="number"
                step="1"
                value={delta}
                onChange={e => setDelta(e.target.value)}
                placeholder="Örn. 5 veya -3"
                required
              />
            </div>

            <div className="form-field full">
              <label>İşlem açıklaması</label>
              <textarea
                value={reason}
                onChange={e => setReason(e.target.value)}
                placeholder="İzin bakiyesi değişikliğinin nedeni..."
                rows={3}
                required
              />
            </div>
          </div>

          {error && (
            <div className="form-error">
              <AlertCircle size={16}/>{error}
            </div>
          )}

          <div className="modal-actions">
            <button
              type="button"
              className="cancel-button"
              onClick={onClose}
            >
              Kapat
            </button>

            <button
              type="submit"
              className="primary-button"
              disabled={loading}
            >
              {loading ? "Kaydediliyor..." : "İzin bakiyesini güncelle"}
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}

function EditEmployeeModal({ employee, onClose, onSaved }) {
  const [form, setForm] = useState({
    firstName: employee.firstName ?? employee.FirstName ?? "",
    lastName: employee.lastName ?? employee.LastName ?? "",
    requiredHoursPerDay: String(employee.requiredHoursPerDay ?? employee.RequiredHoursPerDay ?? 8),
    annualVacationDays: String(employee.annualVacationDays ?? employee.AnnualVacationDays ?? 20)
  });
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  function change(e) {
    setForm(previous => ({ ...previous, [e.target.name]: e.target.value }));
  }

  async function submit(e) {
    e.preventDefault();
    setError("");

    if (!form.firstName.trim() || !form.lastName.trim() ||
        Number(form.requiredHoursPerDay) <= 0 ||
        Number(form.requiredHoursPerDay) > 24 ||
        Number(form.annualVacationDays) < 0) {
      setError("Lütfen personel bilgilerini kontrol edin.");
      return;
    }

    setLoading(true);
    try {
      await api.updateEmployee(employee.id ?? employee.Id, {
        firstName: form.firstName.trim(),
        lastName: form.lastName.trim(),
        requiredHoursPerDay: Number(form.requiredHoursPerDay),
        annualVacationDays: Number(form.annualVacationDays)
      });

      await onSaved();
      onClose();
    } catch (err) {
      setError(err.message || "Personel bilgileri güncellenemedi.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="modal-backdrop" onMouseDown={e => {
      if (e.target === e.currentTarget) onClose();
    }}>
      <section className="employee-modal">
        <div className="modal-header">
          <div>
            <span className="eyebrow">PERSONEL YÖNETİMİ</span>
            <h2>Personeli düzenle</h2>
            <p>Sicil numarası ve e-posta değiştirilemez.</p>
          </div>
          <button className="icon-button" type="button" onClick={onClose}>
            <X size={20}/>
          </button>
        </div>

        <form onSubmit={submit}>
          <div className="form-grid">
            <div className="form-field">
              <label>Ad</label>
              <input name="firstName" value={form.firstName} onChange={change} required/>
            </div>
            <div className="form-field">
              <label>Soyad</label>
              <input name="lastName" value={form.lastName} onChange={change} required/>
            </div>
            <div className="form-field">
              <label>Günlük çalışma saati</label>
              <input type="number" name="requiredHoursPerDay" min="0.1" max="24"
                step="0.1" value={form.requiredHoursPerDay} onChange={change} required/>
            </div>
            <div className="form-field">
              <label>Yıllık izin günü</label>
              <input type="number" name="annualVacationDays" min="0"
                value={form.annualVacationDays} onChange={change} required/>
            </div>
          </div>

          {error && <div className="form-error"><AlertCircle size={16}/>{error}</div>}

          <div className="modal-actions">
            <button type="button" className="cancel-button" onClick={onClose}>Vazgeç</button>
            <button type="submit" className="primary-button" disabled={loading}>
              {loading ? "Kaydediliyor..." : "Değişiklikleri kaydet"}
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}

function ResetEmployeePasswordModal({ employee, onClose }) {
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");

  async function submit(e) {
    e.preventDefault();
    setError("");
    setSuccess("");

    if (password.length < 6) {
      setError("Yeni şifre en az 6 karakter olmalıdır.");
      return;
    }
    if (password !== confirmPassword) {
      setError("Şifreler birbiriyle eşleşmiyor.");
      return;
    }

    setLoading(true);
    try {
      await api.resetEmployeePassword(employee.id ?? employee.Id, password);
      setSuccess("Şifre başarıyla sıfırlandı. Personelin eski oturumları geçersiz kılındı.");
      setPassword("");
      setConfirmPassword("");
    } catch (err) {
      setError(err.message || "Şifre sıfırlanamadı.");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div className="modal-backdrop" onMouseDown={e => {
      if (e.target === e.currentTarget) onClose();
    }}>
      <section className="employee-modal">
        <div className="modal-header">
          <div>
            <span className="eyebrow">GÜVENLİK</span>
            <h2>Şifre sıfırla</h2>
            <p>{getName(employee)} için yeni şifre belirleyin.</p>
          </div>
          <button className="icon-button" type="button" onClick={onClose}>
            <X size={20}/>
          </button>
        </div>

        <form onSubmit={submit}>
          <div className="form-grid">
            <div className="form-field full">
              <label>Yeni şifre</label>
              <input type="password" value={password}
                onChange={e => setPassword(e.target.value)}
                minLength={6} autoComplete="new-password" required/>
            </div>
            <div className="form-field full">
              <label>Yeni şifreyi tekrar girin</label>
              <input type="password" value={confirmPassword}
                onChange={e => setConfirmPassword(e.target.value)}
                minLength={6} autoComplete="new-password" required/>
            </div>
          </div>

          {error && <div className="form-error"><AlertCircle size={16}/>{error}</div>}
          {success && <div className="employee-success"><CircleCheck size={16}/>{success}</div>}

          <div className="modal-actions">
            <button type="button" className="cancel-button" onClick={onClose}>Kapat</button>
            <button type="submit" className="primary-button" disabled={loading}>
              {loading ? "İşleniyor..." : "Şifreyi sıfırla"}
            </button>
          </div>
        </form>
      </section>
    </div>
  );
}

function AdminConfigurationPage({ page, employees, attendance, onRefresh }) {
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [holidays, setHolidays] = useState([]);
  const [schedule, setSchedule] = useState(null);
  const [windowHistory, setWindowHistory] = useState(null);
  const [settings, setSettings] = useState([]);

  const [year, setYear] = useState(new Date().getFullYear());
  const [holidayForm, setHolidayForm] = useState({
    id: null, date: "", name: "", isHalfDay: false
  });

  const [scheduleForm, setScheduleForm] = useState({
    effectiveFrom: new Date().toISOString().slice(0, 10),
    days: [true, true, true, true, true, false, false]
  });

  const [windowForm, setWindowForm] = useState({
    effectiveFrom: new Date().toISOString().slice(0, 10),
    dayAnchorLocalTime: "00:00",
    startLocalTime: "09:00",
    endLocalTime: "18:00",
    checkInOpensLocalTime: "07:00",
    checkInClosesLocalTime: "10:00",
    graceMinutes: 15
  });

  const [settingForm, setSettingForm] = useState({
    CompanyTimeZoneId: "Europe/Istanbul",
    UnpaidBreakThresholdHours: "6",
    UnpaidBreakMinutes: "60",
    HijriAdjustment: "0"
  });

  const [importText, setImportText] = useState("");

  const dayNames = [
    "Pazar", "Pazartesi", "Salı", "Çarşamba",
    "Perşembe", "Cuma", "Cumartesi"
  ];

  function rows(value) {
    if (Array.isArray(value)) return value;
    if (Array.isArray(value?.items)) return value.items;
    if (Array.isArray(value?.data)) return value.data;
    if (Array.isArray(value?.data?.items)) return value.data.items;
    if (Array.isArray(value?.history)) return value.history;
    if (Array.isArray(value?.History)) return value.History;
    return [];
  }

  async function load() {
    setLoading(true);
    setError("");
    setSuccess("");

    try {
      if (page === "holidays") {
        const result = await api.holidays(year);
        setHolidays(rows(result));
      }

      if (page === "schedule") {
        const result = await api.workSchedule();
        setSchedule(result?.data ?? result);
      }

      if (page === "attendanceWindow") {
  const result = await api.attendanceWindow();
  const history = result?.data ?? result;

  setWindowHistory(history);

  const current = history?.current ?? history?.Current;

  if (current) {
    setWindowForm({
      effectiveFrom: (current.effectiveFrom ?? current.EffectiveFrom).slice(0, 10),
      dayAnchorLocalTime: (current.dayAnchorLocalTime ?? current.DayAnchorLocalTime).slice(0, 5),
      startLocalTime: (current.startLocalTime ?? current.StartLocalTime).slice(0, 5),
      endLocalTime: (current.endLocalTime ?? current.EndLocalTime).slice(0, 5),
      checkInOpensLocalTime: (current.checkInOpensLocalTime ?? current.CheckInOpensLocalTime).slice(0, 5),
      checkInClosesLocalTime: (current.checkInClosesLocalTime ?? current.CheckInClosesLocalTime).slice(0, 5),
      graceMinutes: current.graceMinutes ?? current.GraceMinutes
    });
  }
}

      if (page === "settings") {
        const result = await api.settings();
        const list = rows(result);
        const next = { ...settingForm };

        list.forEach(item => {
          const key = item.key ?? item.Key;
          const value = item.value ?? item.Value;
          if (key in next) next[key] = String(value);
        });

        setSettings(list);
        setSettingForm(next);
      }
    } catch (err) {
      setError(err.message || "Veriler yüklenemedi.");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    load();
  }, [page, year]);

  function notifyError(err) {
    setError(err.message || "İşlem gerçekleştirilemedi.");
    setSuccess("");
  }

  async function saveHoliday(e) {
    e.preventDefault();
    setLoading(true);
    setError("");
    setSuccess("");

    try {
      const payload = {
        date: holidayForm.date,
        name: holidayForm.name.trim(),
        isHalfDay: holidayForm.isHalfDay
      };

      if (holidayForm.id) {
        await api.updateHoliday(holidayForm.id, payload);
      } else {
        await api.createHoliday(payload);
      }

      setHolidayForm({ id: null, date: "", name: "", isHalfDay: false });
      setSuccess("Tatil kaydı kaydedildi.");
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  async function removeHoliday(id) {
    if (!window.confirm("Bu tatil kaydını silmek istiyor musunuz?")) return;

    setLoading(true);
    try {
      await api.deleteHoliday(id);
      setSuccess("Tatil kaydı silindi.");
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  async function generateYear() {
    const force = window.confirm(
      "Bu yılın oluşturulmuş tatilleri varsa yeniden oluşturulsun mu? Manuel tatiller korunur."
    );

    setLoading(true);
    setError("");
    setSuccess("");

    try {
      await api.generateHolidays(year, force);
      setSuccess(`${year} yılı resmî tatilleri oluşturuldu.`);
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  async function importHolidayData() {
    try {
      const parsed = JSON.parse(importText);
      if (!Array.isArray(parsed)) {
        throw new Error("JSON içeriği bir dizi olmalıdır.");
      }

      setLoading(true);
      await api.importHolidays(parsed);
      setImportText("");
      setSuccess("Tatil listesi içe aktarıldı.");
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  async function saveSchedule(e) {
    e.preventDefault();
    setLoading(true);
    setError("");
    setSuccess("");

    try {
      await api.createWorkSchedule({
        effectiveFrom: scheduleForm.effectiveFrom,
        days: scheduleForm.days
      });

      setSuccess("Yeni çalışma takvimi sürümü kaydedildi.");
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  async function saveWindow(e) {
    e.preventDefault();

    const minutes = value => {
      const [h, m] = value.split(":").map(Number);
      return h * 60 + m;
    };

    const anchor = minutes(windowForm.dayAnchorLocalTime);
    const since = value => (minutes(value) - anchor + 1440) % 1440;

    if (
      !(since(windowForm.checkInOpensLocalTime) <
        since(windowForm.checkInClosesLocalTime) &&
        since(windowForm.checkInClosesLocalTime) <
        since(windowForm.startLocalTime) &&
        since(windowForm.startLocalTime) <=
        since(windowForm.endLocalTime)) ||
      Number(windowForm.graceMinutes) < 0
    ) {
      setError("Saat aralıkları geçersiz. Giriş açılışı, kapanışı ve vardiya saatlerini kontrol edin.");
      return;
    }

    setLoading(true);
    setError("");
    setSuccess("");

    try {
      await api.createAttendanceWindow({
        effectiveFrom: windowForm.effectiveFrom,
        dayAnchorLocalTime: windowForm.dayAnchorLocalTime + ":00",
        startLocalTime: windowForm.startLocalTime + ":00",
        endLocalTime: windowForm.endLocalTime + ":00",
        checkInOpensLocalTime: windowForm.checkInOpensLocalTime + ":00",
        checkInClosesLocalTime: windowForm.checkInClosesLocalTime + ":00",
        graceMinutes: Number(windowForm.graceMinutes)
      });

      setSuccess("Yeni giriş-çıkış ayarı sürümü kaydedildi.");
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  async function saveSettings(e) {
    e.preventDefault();
    setLoading(true);
    setError("");
    setSuccess("");

    try {
      const values = [
        ["CompanyTimeZoneId", settingForm.CompanyTimeZoneId],
        ["UnpaidBreakThresholdHours", settingForm.UnpaidBreakThresholdHours],
        ["UnpaidBreakMinutes", settingForm.UnpaidBreakMinutes],
        ["HijriAdjustment", settingForm.HijriAdjustment]
      ];

      if (!settingForm.CompanyTimeZoneId.trim()) {
        throw new Error("Saat dilimi boş bırakılamaz.");
      }

      if (
        Number(settingForm.UnpaidBreakThresholdHours) < 0 ||
        Number(settingForm.UnpaidBreakMinutes) < 0 ||
        Number(settingForm.HijriAdjustment) < -2 ||
        Number(settingForm.HijriAdjustment) > 2
      ) {
        throw new Error("Ayar değerlerini kontrol edin. Hicrî düzeltme -2 ile +2 arasında olmalıdır.");
      }

      for (const [key, value] of values) {
        await api.updateSettings({ key, value: String(value) });
      }

      setSuccess("Şirket ayarları güncellendi.");
      await load();
    } catch (err) {
      notifyError(err);
    } finally {
      setLoading(false);
    }
  }

  const historyRows = value => {
    if (Array.isArray(value)) return value;
    return value?.history ?? value?.History ??
      value?.items ?? value?.Items ?? [];
  };

  return (
    <div className="config-page">
      {error && <div className="notice"><AlertCircle size={17}/>{error}</div>}
      {success && <div className="employee-success"><CircleCheck size={17}/>{success}</div>}

      <div className="config-toolbar">
        <div>
          <span className="eyebrow">YÖNETİM AYARLARI</span>
          <p>Kaydettiğiniz değişiklikler backend'e gönderilir.</p>
        </div>
        <button className="outline-button" onClick={load} disabled={loading}>
          <RefreshCw size={16}/> Yenile
        </button>
      </div>

      {page === "holidays" && (
        <>
          <Panel title="Resmî tatil takvimi" subtitle="Tatil kayıtlarını yönetin">
            <div className="table-toolbar">
              <label className="date-filter">
                <span>Yıl</span>
                <input type="number" min="2020" max="2100"
                  value={year} onChange={e => setYear(Number(e.target.value))}/>
              </label>
              <button className="primary-button" onClick={generateYear} disabled={loading}>
                <CalendarDays size={16}/> Yılı otomatik oluştur
              </button>
            </div>

            <form className="config-form" onSubmit={saveHoliday}>
              <div className="form-grid">
                <div className="form-field">
                  <label>Tarih</label>
                  <input type="date" value={holidayForm.date}
                    onChange={e => setHolidayForm({...holidayForm,date:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Tatil adı</label>
                  <input value={holidayForm.name}
                    onChange={e => setHolidayForm({...holidayForm,name:e.target.value})}
                    placeholder="Örn. Cumhuriyet Bayramı" required/>
                </div>
                <label className="config-checkbox">
                  <input type="checkbox" checked={holidayForm.isHalfDay}
                    onChange={e => setHolidayForm({...holidayForm,isHalfDay:e.target.checked})}/>
                  Yarım gün tatil
                </label>
              </div>
              <div className="modal-actions">
                {holidayForm.id && <button type="button" className="cancel-button"
                  onClick={() => setHolidayForm({id:null,date:"",name:"",isHalfDay:false})}>Vazgeç</button>}
                <button className="primary-button" disabled={loading}>
                  {holidayForm.id ? "Tatili güncelle" : "Tatil ekle"}
                </button>
              </div>
            </form>

            <div className="table-scroll">
              <table>
                <thead><tr><th>TARİH</th><th>TATİL</th><th>TÜR</th><th>KAYNAK</th><th>İŞLEM</th></tr></thead>
                <tbody>
                  {holidays.map(item => {
                    const id = item.id ?? item.Id;
                    return <tr key={id}>
                      <td>{formatDate(item.date ?? item.Date)}</td>
                      <td>{item.name ?? item.Name}</td>
                      <td>{(item.isHalfDay ?? item.IsHalfDay) ? "Yarım gün" : "Tam gün"}</td>
                      <td>{item.source ?? item.Source}</td>
                      <td>
                        <div className="employee-actions">
                          <button className="icon-button" title="Düzenle"
                            onClick={() => setHolidayForm({
                              id,
                              date: String(item.date ?? item.Date).slice(0,10),
                              name: item.name ?? item.Name ?? "",
                              isHalfDay: item.isHalfDay ?? item.IsHalfDay ?? false
                            })}><Pencil size={16}/></button>
                          <button className="icon-button danger-action" title="Sil"
                            onClick={() => removeHoliday(id)}><UserX size={16}/></button>
                        </div>
                      </td>
                    </tr>;
                  })}
                </tbody>
              </table>
              {!holidays.length && <EmptyState title="Bu yıl için tatil kaydı yok"/>}
            </div>
          </Panel>

          <Panel title="Toplu tatil içe aktarma" subtitle="Backend'in desteklediği JSON tatil dizisini yükleyin">
            <div className="form-field">
              <label>JSON</label>
              <textarea rows={5} value={importText}
                onChange={e => setImportText(e.target.value)}
                placeholder={'[{"date":"2027-01-01","name":"Yılbaşı","isHalfDay":false}]'}/>
            </div>
            <button className="primary-button" onClick={importHolidayData}
              disabled={loading || !importText.trim()}>
              JSON içe aktar
            </button>
          </Panel>
        </>
      )}

      {page === "schedule" && (
        <>
          <Panel title="Yeni çalışma takvimi sürümü"
            subtitle="Değişiklikler seçtiğiniz tarihten itibaren geçerli olur">
            <form className="config-form" onSubmit={saveSchedule}>
              <div className="form-field">
                <label>Geçerlilik başlangıcı</label>
                <input type="date" value={scheduleForm.effectiveFrom}
                  onChange={e => setScheduleForm({...scheduleForm,effectiveFrom:e.target.value})}
                  required/>
              </div>

              <div className="schedule-days">
                {dayNames.map((name,index) => (
                  <label key={index} className="schedule-day">
                    <input type="checkbox" checked={scheduleForm.days[index]}
                      onChange={e => setScheduleForm(previous => ({
                        ...previous,
                        days: previous.days.map((value,i) => i === index ? e.target.checked : value)
                      }))}/>
                    <span>{name}</span>
                    <small>{scheduleForm.days[index] ? "Çalışma günü" : "Tatil günü"}</small>
                  </label>
                ))}
              </div>

              <button className="primary-button" disabled={loading}>
                Yeni takvim sürümünü kaydet
              </button>
            </form>
          </Panel>

          <Panel title="Mevcut takvim ve sürüm geçmişi">
            <pre className="config-json">
              {JSON.stringify(schedule, null, 2)}
            </pre>
            <p className="config-hint">Backend yanıtındaki mevcut ve geçmiş sürümler burada görüntülenir.</p>
          </Panel>
        </>
      )}

      {page === "attendanceWindow" && (
        <>
          <Panel title="Giriş-çıkış zaman ayarları"
            subtitle="Gece vardiyası dahil, devam gününün başlangıcını tanımlayın">
            <form className="config-form" onSubmit={saveWindow}>
              <div className="form-grid">
                <div className="form-field">
                  <label>Geçerlilik tarihi</label>
                  <input type="date" value={windowForm.effectiveFrom}
                    onChange={e => setWindowForm({...windowForm,effectiveFrom:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Devam günü başlangıcı</label>
                  <input type="time" value={windowForm.dayAnchorLocalTime}
                    onChange={e => setWindowForm({...windowForm,dayAnchorLocalTime:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Vardiya başlangıcı</label>
                  <input type="time" value={windowForm.startLocalTime}
                    onChange={e => setWindowForm({...windowForm,startLocalTime:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Vardiya bitişi</label>
                  <input type="time" value={windowForm.endLocalTime}
                    onChange={e => setWindowForm({...windowForm,endLocalTime:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Giriş açılışı</label>
                  <input type="time" value={windowForm.checkInOpensLocalTime}
                    onChange={e => setWindowForm({...windowForm,checkInOpensLocalTime:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Giriş kapanışı</label>
                  <input type="time" value={windowForm.checkInClosesLocalTime}
                    onChange={e => setWindowForm({...windowForm,checkInClosesLocalTime:e.target.value})} required/>
                </div>
                <div className="form-field">
                  <label>Geç kalma toleransı (dakika)</label>
                  <input type="number" min="0" value={windowForm.graceMinutes}
                    onChange={e => setWindowForm({...windowForm,graceMinutes:e.target.value})} required/>
                </div>
              </div>
              <button className="primary-button" disabled={loading}>
                Yeni ayar sürümünü kaydet
              </button>
            </form>
          </Panel>

          <Panel title="Mevcut ayarlar ve geçmiş sürümler">
            <pre className="config-json">{JSON.stringify(windowHistory, null, 2)}</pre>
          </Panel>
        </>
      )}

      {page === "settings" && (
        <Panel title="Şirket ayarları" subtitle="Sistem genelinde kullanılan yapılandırmalar">
          <form className="config-form" onSubmit={saveSettings}>
            <div className="form-grid">
              <div className="form-field full">
                <label>Şirket saat dilimi</label>
                <input value={settingForm.CompanyTimeZoneId}
                  onChange={e => setSettingForm({...settingForm,CompanyTimeZoneId:e.target.value})}
                  placeholder="Europe/Istanbul" required/>
              </div>
              <div className="form-field">
                <label>Ücretsiz mola eşiği (saat)</label>
                <input type="number" min="0" value={settingForm.UnpaidBreakThresholdHours}
                  onChange={e => setSettingForm({...settingForm,UnpaidBreakThresholdHours:e.target.value})}/>
              </div>
              <div className="form-field">
                <label>Ücretsiz mola süresi (dakika)</label>
                <input type="number" min="0" value={settingForm.UnpaidBreakMinutes}
                  onChange={e => setSettingForm({...settingForm,UnpaidBreakMinutes:e.target.value})}/>
              </div>
              <div className="form-field">
                <label>Hicrî takvim düzeltmesi (-2 / +2)</label>
                <input type="number" min="-2" max="2" value={settingForm.HijriAdjustment}
                  onChange={e => setSettingForm({...settingForm,HijriAdjustment:e.target.value})}/>
              </div>
            </div>
            <button className="primary-button" disabled={loading}>
              Şirket ayarlarını kaydet
            </button>
          </form>
        </Panel>
      )}

      {loading && <p className="config-hint">İşlem gerçekleştiriliyor...</p>}
    </div>
  );
}


function ChangeOwnPasswordModal({ onClose, onChanged }) {
  const [oldPassword, setOldPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  async function submit(e) {
    e.preventDefault(); setError("");
    if (newPassword.length < 6) return setError("Yeni şifre en az 6 karakter olmalıdır.");
    if (newPassword !== confirmPassword) return setError("Yeni şifreler eşleşmiyor.");
    setLoading(true);
    try {
      await api.changePassword({ oldPassword, newPassword });
      onChanged?.(); onClose();
    } catch (err) { setError(err.message || "Şifre değiştirilemedi."); }
    finally { setLoading(false); }
  }
  return <div className="modal-backdrop" onMouseDown={e => { if (e.target === e.currentTarget) onClose(); }}>
    <section className="employee-modal"><div className="modal-header"><div><span className="eyebrow">HESAP GÜVENLİĞİ</span><h2>Şifremi değiştir</h2><p>Hesabınızın şifresini güncelleyin.</p></div><button className="icon-button" type="button" onClick={onClose}><X size={20}/></button></div>
      <form onSubmit={submit}><div className="form-grid"><div className="form-field full"><label>Mevcut şifre</label><input type="password" autoComplete="current-password" value={oldPassword} onChange={e=>setOldPassword(e.target.value)} required/></div><div className="form-field full"><label>Yeni şifre</label><input type="password" autoComplete="new-password" minLength={6} value={newPassword} onChange={e=>setNewPassword(e.target.value)} required/></div><div className="form-field full"><label>Yeni şifreyi tekrar girin</label><input type="password" autoComplete="new-password" minLength={6} value={confirmPassword} onChange={e=>setConfirmPassword(e.target.value)} required/></div></div>
      {error && <div className="form-error"><AlertCircle size={16}/>{error}</div>}<div className="modal-actions"><button type="button" className="cancel-button" onClick={onClose}>Vazgeç</button><button type="submit" className="primary-button" disabled={loading}>{loading ? "Kaydediliyor..." : "Şifreyi değiştir"}</button></div></form>
    </section></div>;
}

function EmployeePanel({ onSignOut }) {
  const [profile, setProfile] = useState(null);
  const [showChangePassword, setShowChangePassword] = useState(false);
  const [historyFrom, setHistoryFrom] = useState(`${new Date().getFullYear()}-01-01`);
  const [historyTo, setHistoryTo] = useState(new Date().toISOString().slice(0, 10));
  const [attendance, setAttendance] = useState([]);
  const [leaves, setLeaves] = useState([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState("");
  const [error, setError] = useState("");
  const [success, setSuccess] = useState("");
  const [leaveForm, setLeaveForm] = useState({
    type: "0",
    startDate: "",
    endDate: "",
    reason: ""
  });

  async function loadMyData() {
    setLoading(true);
    setError("");

    // AttendanceController requires both query parameters.
    const from = historyFrom;
    const to = historyTo;

    const results = await Promise.allSettled([
      api.me(),
      api.myAttendance({ from, to }),
      api.myLeaves()
    ]);

    const errors = [];
    if (results[0].status === "fulfilled") {
      setProfile(results[0].value?.data ?? results[0].value);
    } else {
      errors.push(`Personel bilgileri: ${results[0].reason?.message || "yüklenemedi"}`);
    }

    if (results[1].status === "fulfilled") {
      setAttendance(getRows(results[1].value));
    } else {
      errors.push(`Devam kayıtları: ${results[1].reason?.message || "yüklenemedi"}`);
    }

    if (results[2].status === "fulfilled") {
      setLeaves(getRows(results[2].value));
    } else {
      errors.push(`İzinler: ${results[2].reason?.message || "yüklenemedi"}`);
    }

    if (errors.length) setError(errors.join(" | "));
    setLoading(false);
  }

  useEffect(() => {
    loadMyData();
  }, []);

  async function listAttendanceHistory() {
    if (!historyFrom || !historyTo || historyFrom > historyTo) {
      setError("Lütfen geçerli bir başlangıç ve bitiş tarihi seçin.");
      return;
    }
    setLoading(true);
    setError("");
    try {
      const result = await api.myAttendance({ from: historyFrom, to: historyTo });
      setAttendance(getRows(result));
    } catch (err) {
      setError(err.message || "Devam geçmişi yüklenemedi.");
    } finally {
      setLoading(false);
    }
  }

  async function attendanceAction(action) {
    setBusy(action);
    setError("");
    setSuccess("");
    try {
      if (action === "check-in") await api.checkIn();
      else await api.checkOut();
      setSuccess(action === "check-in"
        ? "İşe giriş kaydınız alındı."
        : "İşten çıkış kaydınız alındı.");
      await loadMyData();
    } catch (err) {
      setError(err.message || "Devam işlemi gerçekleştirilemedi.");
    } finally {
      setBusy("");
    }
  }

  async function submitLeave(e) {
    e.preventDefault();
    setError("");
    setSuccess("");
    if (!leaveForm.startDate || !leaveForm.endDate || leaveForm.startDate > leaveForm.endDate) {
      setError("Lütfen geçerli bir izin tarih aralığı seçin.");
      return;
    }

    setBusy("leave");
    try {
      await api.createMyLeave({
        type: Number(leaveForm.type),
        startDate: leaveForm.startDate,
        endDate: leaveForm.endDate,
        reason: leaveForm.reason.trim()
      });
      setSuccess("İzin talebiniz oluşturuldu.");
      setLeaveForm({ type: "0", startDate: "", endDate: "", reason: "" });
      await loadMyData();
    } catch (err) {
      setError(err.message || "İzin talebi oluşturulamadı.");
    } finally {
      setBusy("");
    }
  }

  async function cancelLeave(id) {
    if (!window.confirm("Bekleyen izin talebinizi iptal etmek istiyor musunuz?")) return;
    setBusy(`cancel-${id}`);
    setError("");
    setSuccess("");
    try {
      await api.cancelMyLeave(id);
      setSuccess("İzin talebiniz iptal edildi.");
      await loadMyData();
    } catch (err) {
      setError(err.message || "İzin talebi iptal edilemedi.");
    } finally {
      setBusy("");
    }
  }

  const person = profile?.employee ?? profile?.Employee ?? profile ?? {};
  const fullName = getName(person);
  const balance =
    profile?.vacationBalance ?? profile?.remainingVacationDays ??
    profile?.leaveBalance ?? profile?.VacationBalance ??
    person?.vacationBalance ?? person?.remainingVacationDays ?? "—";
  const now = new Date();
  const today = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}-${String(now.getDate()).padStart(2, "0")}`;
  const todayRecord = attendance.find(item =>
    String(item.attendanceDate ?? item.AttendanceDate ?? "").slice(0, 10) === today
  );
  const pendingLeaves = leaves.filter(item =>
    String(item.status ?? item.Status).toLowerCase() === "pending" ||
    String(item.status ?? item.Status) === "0"
  );

  return (
    <div className="employee-portal">
      <header className="employee-portal-header">
        <div className="employee-portal-brand">
          <div className="brand-mark">A</div>
          <div><b>Attendance</b><span>PERSONEL PORTALI</span></div>
        </div>
        <div className="employee-portal-user">
          <div className="employee-portal-avatar">{getInitials(fullName)}</div>
          <div><b>{fullName}</b><small>{person.code ?? person.employeeCode ?? "Personel"}</small></div>
          <button className="outline-button" type="button" onClick={() => setShowChangePassword(true)}><KeyRound size={16}/> Şifremi değiştir</button>
          <button className="outline-button" onClick={onSignOut}><LogOut size={16}/> Çıkış</button>
        </div>
      </header>

      <main className="employee-portal-content">
        <div className="employee-welcome">
          <span className="eyebrow">PERSONEL PANELİ</span>
          <h1>Merhaba, {person.firstName ?? person.FirstName ?? fullName} 👋</h1>
          <p>Devam durumunuzu ve izin taleplerinizi buradan takip edebilirsiniz.</p>
        </div>

        {error && <div className="notice"><AlertCircle size={17}/>{error}</div>}
        {success && <div className="employee-success"><CircleCheck size={17}/>{success}</div>}

        <div className="employee-portal-stats">
          <div className="employee-portal-stat"><span>Günlük çalışma süresi</span><strong>{person.requiredHoursPerDay ?? person.RequiredHoursPerDay ?? profile?.requiredHoursPerDay ?? "—"} saat</strong></div>
          <div className="employee-portal-stat"><span>Kalan yıllık izin</span><strong>{balance}{balance === "—" ? "" : " gün"}</strong></div>
          <div className="employee-portal-stat"><span>Bekleyen izin talebi</span><strong>{pendingLeaves.length}</strong></div>
        </div>

        <section className="employee-portal-card">
          <div className="employee-card-heading">
            <div><h2>Bugünkü devam kaydım</h2><p>Giriş ve çıkış işlemlerinizi buradan yapın.</p></div>
            <button className="outline-button" onClick={loadMyData} disabled={loading}><RefreshCw size={16}/> Yenile</button>
          </div>
          <div className="employee-attendance-actions">
            <div className="employee-attendance-time">
              <span>Bugünkü giriş</span>
              <strong>{formatDateTime(todayRecord?.checkInAtUtc ?? todayRecord?.CheckInAtUtc)}</strong>
            </div>
            <div className="employee-attendance-time">
              <span>Bugünkü çıkış</span>
              <strong>{formatDateTime(todayRecord?.checkOutAtUtc ?? todayRecord?.CheckOutAtUtc)}</strong>
            </div>
            <div className="employee-action-buttons">
              <button className="primary-button" onClick={() => attendanceAction("check-in")} disabled={!!busy || loading || !!(todayRecord?.checkInAtUtc ?? todayRecord?.CheckInAtUtc)}>
                <Clock3 size={16}/> {busy === "check-in" ? "Kaydediliyor..." : (todayRecord?.checkInAtUtc ?? todayRecord?.CheckInAtUtc) ? "Giriş kaydedildi" : "İşe giriş yap"}
              </button>
              <button className="outline-button" onClick={() => attendanceAction("check-out")} disabled={!!busy || loading || !(todayRecord?.checkInAtUtc ?? todayRecord?.CheckInAtUtc) || !!(todayRecord?.checkOutAtUtc ?? todayRecord?.CheckOutAtUtc)}>
                <LogOut size={16}/> {busy === "check-out" ? "Kaydediliyor..." : (todayRecord?.checkOutAtUtc ?? todayRecord?.CheckOutAtUtc) ? "Çıkış kaydedildi" : "İşten çıkış yap"}
              </button>
            </div>
          </div>
        </section>

        <div className="employee-portal-columns">
          <section className="employee-portal-card">
            <div className="employee-card-heading"><div><h2>İzin talebi oluştur</h2><p>Yeni bir izin talebini yönetime iletin.</p></div></div>
            <form className="employee-leave-form" onSubmit={submitLeave}>
              <label>İzin türü
                <select value={leaveForm.type} onChange={e => setLeaveForm({ ...leaveForm, type: e.target.value })}>
                  <option value="0">Yıllık izin</option>
                  <option value="1">Hastalık izni</option>
                  <option value="2">Ücretsiz izin</option>
                </select>
              </label>
              <label>Başlangıç tarihi<input type="date" value={leaveForm.startDate} onChange={e => setLeaveForm({ ...leaveForm, startDate: e.target.value })} required/></label>
              <label>Bitiş tarihi<input type="date" value={leaveForm.endDate} min={leaveForm.startDate || undefined} onChange={e => setLeaveForm({ ...leaveForm, endDate: e.target.value })} required/></label>
              <label>Açıklama<textarea value={leaveForm.reason} onChange={e => setLeaveForm({ ...leaveForm, reason: e.target.value })} rows={3} maxLength={500} placeholder="İzin gerekçenizi yazın..."/><small>{leaveForm.reason.length}/500 karakter</small></label>
              <button className="primary-button" type="submit" disabled={!!busy}>{busy === "leave" ? "Gönderiliyor..." : "İzin talebini gönder"}</button>
            </form>
          </section>

          <section className="employee-portal-card">
            <div className="employee-card-heading"><div><h2>İzin taleplerim</h2><p>Talep durumlarınızı takip edin.</p></div></div>
            {leaves.length === 0 ? <EmptyState title="Henüz izin talebiniz yok"/> :
              <div className="employee-leave-list">
                {leaves.map((item, index) => {
                  const id = item.id ?? item.Id;
                  const status = statusInfo(item.status ?? item.Status);
                  const pending = String(item.status ?? item.Status).toLowerCase() === "pending" || String(item.status ?? item.Status) === "0";
                  return <div className="employee-leave-item" key={id ?? index}>
                    <div><b>{formatDate(item.startDate ?? item.StartDate)} – {formatDate(item.endDate ?? item.EndDate)}</b><small>{item.reason ?? item.Reason ?? "Açıklama yok"}</small></div>
                    <div className="employee-leave-actions" style={{ display: "flex", alignItems: "center", justifyContent: "flex-end", gap: "12px", flexShrink: 0 }}>
                      <span className={`status-pill ${status.type}`}><i/>{status.label}</span>
                      {pending && <button
                        className="reject-button"
                        type="button"
                        disabled={!!busy}
                        onClick={() => cancelLeave(id)}
                        style={{
                          display: "inline-flex",
                          alignItems: "center",
                          justifyContent: "center",
                          minWidth: "76px",
                          minHeight: "36px",
                          padding: "7px 14px",
                          border: "1px solid #f0c8c8",
                          borderRadius: "9px",
                          background: "#fff5f5",
                          color: "#c24141",
                          font: "inherit",
                          fontSize: "12px",
                          fontWeight: 600,
                          lineHeight: 1.2,
                          cursor: busy ? "not-allowed" : "pointer",
                          opacity: busy ? 0.6 : 1
                        }}
                      >İptal</button>}
                    </div>
                  </div>;
                })}
              </div>
            }
          </section>
        </div>

        <section className="employee-portal-card">
          <div className="employee-card-heading history-card-heading">
            <div><h2>Devam geçmişim</h2><p>Kişisel giriş ve çıkış kayıtlarınızı tarih aralığına göre görüntüleyin.</p></div>
            <div className="history-date-filters">
              <label>Başlangıç<input type="date" value={historyFrom} onChange={e => setHistoryFrom(e.target.value)}/></label>
              <label>Bitiş<input type="date" min={historyFrom || undefined} value={historyTo} onChange={e => setHistoryTo(e.target.value)}/></label>
              <button type="button" className="primary-button" onClick={listAttendanceHistory} disabled={loading}><Search size={15}/> Kayıtları listele</button>
            </div>
          </div>
          {attendance.length === 0 ? <EmptyState title="Devam kaydı bulunmuyor"/> :
            <div className="table-scroll"><table><thead><tr><th>TARİH</th><th>GİRİŞ</th><th>ÇIKIŞ</th><th>DURUM</th></tr></thead>
              <tbody>{attendance.map((item, index) => {
                const checkIn = item.checkInAtUtc ?? item.CheckInAtUtc;
                const checkOut = item.checkOutAtUtc ?? item.CheckOutAtUtc;
                return <tr key={item.id ?? item.Id ?? index}>
                  <td>{formatDate(item.attendanceDate ?? item.AttendanceDate)}</td>
                  <td>{formatDateTime(checkIn)}</td><td>{formatDateTime(checkOut)}</td>
                  <td><span className={`status-pill ${checkOut ? "success" : checkIn ? "warning" : "danger"}`}><i/>{checkOut ? "Tamamlandı" : checkIn ? "Çıkış bekleniyor" : "Eksik kayıt"}</span></td>
                </tr>;
              })}</tbody>
            </table></div>
          }
        </section>
        <footer className="page-footer"><span>© {new Date().getFullYear()} AttendanceSystem</span><span>Personel Portalı · Güvenli oturum</span></footer>
      {showChangePassword && <ChangeOwnPasswordModal onClose={() => setShowChangePassword(false)} onChanged={() => setSuccess("Şifreniz başarıyla değiştirildi.")}/>} 
      </main>
    </div>
  );
}

function AttendanceFormModal({ employees, record, onClose, onSaved }) {
  const toLocalInput = value => {
    const date = parseUtcDateTime(value);
    if (!date) return "";

    const pad = part => String(part).padStart(2, "0");
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`;
  };
  const [employeeId, setEmployeeId] = useState(String(record?.employeeId ?? record?.EmployeeId ?? ""));
  const [attendanceDate, setAttendanceDate] = useState(String(record?.attendanceDate ?? record?.AttendanceDate ?? new Date().toISOString().slice(0,10)).slice(0,10));
  const [checkIn, setCheckIn] = useState(toLocalInput(record?.checkInAtUtc ?? record?.CheckInAtUtc));
  const [checkOut, setCheckOut] = useState(toLocalInput(record?.checkOutAtUtc ?? record?.CheckOutAtUtc));
  const [notes, setNotes] = useState(record?.notes ?? record?.Notes ?? "");
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  async function submit(e) {
    e.preventDefault(); setError("");
    if (!record && !employeeId) return setError("Lütfen personel seçin.");
    if (!attendanceDate || !checkIn) return setError("Tarih ve giriş zamanı zorunludur.");
    if (checkOut && new Date(checkOut) <= new Date(checkIn)) return setError("Çıkış zamanı giriş zamanından sonra olmalıdır.");
    setLoading(true);
    const payload = {
      ...(record ? {} : { employeeId: Number(employeeId), attendanceDate }),
      checkInAtUtc: new Date(checkIn).toISOString(),
      checkOutAtUtc: checkOut ? new Date(checkOut).toISOString() : null,
      notes: notes.trim() || null
    };
    try {
      if (record) await api.correctAttendance(record.id ?? record.Id, payload);
      else await api.createAdminAttendance(payload);
      await onSaved?.(); onClose();
    } catch (err) { setError(err.message || "Devam kaydı kaydedilemedi."); }
    finally { setLoading(false); }
  }
  return <div className="modal-backdrop" onMouseDown={e => { if (e.target === e.currentTarget) onClose(); }}><section className="employee-modal attendance-form-modal">
    <div className="modal-header"><div><span className="eyebrow">DEVAM KAYDI</span><h2>{record ? "Kaydı düzelt" : "Yeni devam kaydı"}</h2><p>{record ? formatDate(record.attendanceDate ?? record.AttendanceDate) : "Personel için devam kaydı oluşturun."}</p></div><button className="icon-button" type="button" onClick={onClose}><X size={20}/></button></div>
    <form onSubmit={submit}><div className="form-grid">{!record && <div className="form-field full"><label>Personel</label><select value={employeeId} onChange={e=>setEmployeeId(e.target.value)} required><option value="">Personel seçin</option>{employees.map(person=><option key={person.id ?? person.Id} value={person.id ?? person.Id}>{getName(person)} · {person.code ?? person.employeeCode ?? ""}</option>)}</select></div>}
      {!record && <div className="form-field full"><label>Devam tarihi</label><input type="date" value={attendanceDate} onChange={e=>setAttendanceDate(e.target.value)} required/></div>}
      <div className="form-field"><label>Giriş zamanı</label><input type="datetime-local" value={checkIn} onChange={e=>setCheckIn(e.target.value)} required/></div><div className="form-field"><label>Çıkış zamanı</label><input type="datetime-local" value={checkOut} onChange={e=>setCheckOut(e.target.value)}/></div><div className="form-field full"><label>Not</label><textarea rows={3} maxLength={500} value={notes} onChange={e=>setNotes(e.target.value)}/></div></div>
      {error && <div className="form-error"><AlertCircle size={16}/>{error}</div>}<div className="modal-actions"><button type="button" className="cancel-button" onClick={onClose}>İptal</button><button type="submit" className="primary-button" disabled={loading}>{loading ? "Kaydediliyor..." : record ? "Düzeltmeyi kaydet" : "Kaydı oluştur"}</button></div></form>
  </section></div>;
}

export default function App() {
  const [authenticated, setAuthenticated] = useState(!!getToken());
  const [page, setPage] = useState("dashboard");
  const [mobileOpen, setMobileOpen] = useState(false);
  const [modalOpen, setModalOpen] = useState(false);
  // Devam kaydı oluşturma/düzeltme penceresi durumu
  const [attendanceFormOpen, setAttendanceFormOpen] = useState(false);
  const [attendanceFormRecord, setAttendanceFormRecord] = useState(null);
  const [detailsEmployee, setDetailsEmployee] = useState(null);
const [editEmployee, setEditEmployee] = useState(null);
const [passwordEmployee, setPasswordEmployee] = useState(null);
const [employeeActionBusy, setEmployeeActionBusy] = useState(false);
  const [search, setSearch] = useState("");
  const [filter, setFilter] = useState("all");
  const [attendanceEmployee, setAttendanceEmployee] = useState("all");
  const [attendanceFrom, setAttendanceFrom] = useState("");
  const [attendanceTo, setAttendanceTo] = useState("");
  const [leaveStatus, setLeaveStatus] = useState("all");
  const [leaveEmployee, setLeaveEmployee] = useState("all");
  const [leaveBusyId, setLeaveBusyId] = useState(null);
  const [reportType, setReportType] = useState("attendance");
  const [reportFrom, setReportFrom] = useState(new Date(new Date().getFullYear(), 0, 1).toISOString().slice(0,10));
  const [reportTo, setReportTo] = useState(new Date().toISOString().slice(0,10));
  const [reportResult, setReportResult] = useState(null);
  const [reportLoading, setReportLoading] = useState(false);
  const [reportError, setReportError] = useState("");
  const [reportEmployee, setReportEmployee] = useState("all");
  const [data, setData] = useState({
  employees: [],
  attendance: [],
  leaves: []
});

const [pagination, setPagination] = useState({
  employees: { page: 1, pageSize: 10, total: 0 },
  attendance: { page: 1, pageSize: 10, total: 0 },
  leaves: { page: 1, pageSize: 10, total: 0 }
});
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function refresh() {
  if (!authenticated) return;
  setLoading(true);
  setError("");

  const results = await Promise.allSettled([
    api.employees({ page: 1, pageSize: 10 }),
    api.attendance({ page: 1, pageSize: 10 }),
    api.leaves({ page: 1, pageSize: 10 })
  ]);

  const keys = ["employees", "attendance", "leaves"];

  setData(previous => {
    const next = { ...previous };

    results.forEach((result, index) => {
      if (result.status === "fulfilled") {
        const key = keys[index];
        next[key] = getRows(result.value);
      }
    });

    return next;
  });

  setPagination(previous => {
    const next = { ...previous };

    results.forEach((result, index) => {
      if (result.status === "fulfilled") {
        const key = keys[index];
        const response = result.value?.data ?? result.value;

        next[key] = {
          page: response?.page ?? 1,
          pageSize: response?.pageSize ?? 10,
          total: response?.total ?? response?.totalCount ?? 0
        };
      }
    });

    return next;
  });

  const rejected = results.filter(x => x.status === "rejected");

  if (rejected.length) {
    setError("Bazı veriler yüklenemedi. Oturumunuzun geçerli olduğunu ve API bağlantısını kontrol edin.");
  }

  setLoading(false);
}

  useEffect(() => {
    refresh();
  }, [authenticated]);

  const filteredEmployees = useMemo(() => {
    return data.employees.filter(person => {
      const term = search.toLowerCase();
      const matchesSearch = [
        getName(person),
        (person.code || person.employeeCode || person.EmployeeCode)
      ].some(value => String(value || "").toLowerCase().includes(term));

      const matchesFilter = filter === "all" ||
        (filter === "active" && (person.isActive ?? person.IsActive) !== false) ||
        (filter === "inactive" && (person.isActive ?? person.IsActive) === false);

      return matchesSearch && matchesFilter;
    });
  }, [data.employees, search, filter]);

  const filteredAttendance = data.attendance.filter(record => {
    const employeeId = String(record.employeeId ?? record.EmployeeId ?? "");
    const recordDate = String(record.attendanceDate ?? record.AttendanceDate ?? "").slice(0, 10);
    return (attendanceEmployee === "all" || employeeId === attendanceEmployee) &&
      (!attendanceFrom || recordDate >= attendanceFrom) &&
      (!attendanceTo || recordDate <= attendanceTo);
  });

  const filteredLeaves = data.leaves.filter(record => {
    const employeeId = String(record.employeeId ?? record.EmployeeId ?? "");
    const raw = String(record.status ?? record.Status ?? "").toLowerCase();
    const normalized = raw === "0" ? "pending" : raw === "1" ? "approved" : raw === "2" ? "rejected" : raw === "3" ? "cancelled" : raw;
    return (leaveEmployee === "all" || employeeId === leaveEmployee) &&
      (leaveStatus === "all" || normalized === leaveStatus);
  });

  async function decideLeave(id, decision) {
    const action = decision === "approve" ? "onaylamak" : "reddetmek";
    if (!window.confirm(`Bu izin talebini ${action} istediğinize emin misiniz?`)) return;
    setLeaveBusyId(id);
    setError("");
    try {
      if (decision === "approve") await api.approveLeave(id);
      else await api.rejectLeave(id);
      await refresh();
    } catch (err) {
      setError(err.message || "İzin işlemi tamamlanamadı.");
    } finally {
      setLeaveBusyId(null);
    }
  }

async function viewEmployee(id) {
  setEmployeeActionBusy(true);
  setError("");
  try {
    const result = await api.getEmployee(id);
    setDetailsEmployee(result?.data ?? result);
  } catch (err) {
    setError(err.message || "Personel detayları yüklenemedi.");
  } finally {
    setEmployeeActionBusy(false);
  }
}

async function changeEmployeeStatus(employee, action) {
  const id = employee.id ?? employee.Id;
  const name = getName(employee);
  const deactivate = action === "deactivate";

  const message = deactivate
    ? `${name} adlı personeli pasifleştirmek istiyor musunuz? Personel sisteme giriş yapamayacaktır.`
    : `${name} adlı personeli yeniden aktifleştirmek istiyor musunuz?`;

  if (!window.confirm(message)) return;

  setEmployeeActionBusy(true);
  setError("");

  try {
    if (deactivate) {
      await api.deactivateEmployee(id);
    } else {
      await api.reactivateEmployee(id);
    }
    await refresh();
  } catch (err) {
    setError(err.message || "Personel durumu değiştirilemedi.");
  } finally {
    setEmployeeActionBusy(false);
  }
}
function changePage(key, direction) {
  setPagination(previous => {
    const current = previous[key];
    const totalPages = Math.max(
      1,
      Math.ceil(current.total / current.pageSize)
    );

    const nextPage = Math.min(
      totalPages,
      Math.max(1, current.page + direction)
    );

    return {
      ...previous,
      [key]: {
        ...current,
        page: nextPage
      }
    };
  });
}

async function loadPage(key, page) {
  const loaders = {
    employees: api.employees,
    attendance: api.attendance,
    leaves: api.leaves
  };

  const current = pagination[key];

  try {
    setLoading(true);
    setError("");

    const result = await loaders[key]({
      page,
      pageSize: current.pageSize
    });

    const response = result?.data ?? result;

    setData(previous => ({
      ...previous,
      [key]: getRows(result)
    }));

    setPagination(previous => ({
      ...previous,
      [key]: {
        page: response?.page ?? page,
        pageSize: response?.pageSize ?? current.pageSize,
        total: response?.total ?? response?.totalCount ?? 0
      }
    }));
  } catch (err) {
    setError(err.message || "Sayfa yüklenemedi.");
  } finally {
    setLoading(false);
  }
}

  async function generateReport() {
    if (!reportFrom || !reportTo || reportFrom > reportTo) {
      setReportError("Geçerli bir başlangıç ve bitiş tarihi seçin.");
      return;
    }
    const span = (new Date(reportTo) - new Date(reportFrom)) / 86400000;
    if (span > 366) {
      setReportError("Rapor tarih aralığı 366 günü geçemez.");
      return;
    }
    setReportLoading(true);
    setReportError("");
    setReportResult(null);
    try {
      const result = await api.report(reportType, {
  from: reportFrom,
  to: reportTo,
  employeeIds: reportEmployee === "all" ? [] : [reportEmployee]
});
console.log("RAPOR API YANITI:", result);
      setReportResult(result);
    } catch (err) {
      setReportError(err.message || "Rapor oluşturulamadı.");
    } finally {
      setReportLoading(false);
    }
  }

  const activeCount = data.employees.filter(
  x => (x.isActive ?? x.IsActive) !== false
).length;

  
if (!authenticated) {
  return (
    <Login
      onLogin={async (credentials, selectedRole) => {
        await login(credentials);

        const actualRole = String(getRoleFromToken() ?? "").toLowerCase();

        if (actualRole !== selectedRole) {
          logout();

          throw new Error(
            selectedRole === "admin"
              ? "Bu hesap yönetici hesabı değil. Lütfen doğru paneli seçin."
              : "Bu hesap personel hesabı değil. Lütfen doğru paneli seçin."
          );
        }

        setAuthenticated(true);
      }}
    />
  );
}


  const currentRole = String(getRoleFromToken() ?? "").toLowerCase();
  if (currentRole === "employee") {
    return <EmployeePanel onSignOut={() => {
      logout();
      setAuthenticated(false);
    }} />;
  }

  if (currentRole !== "admin") {
    return (
      <main className="login-page">
        <section className="login-card">
          <div className="login-brand"><div className="brand-mark">A</div><div><b>Attendance</b><span>MANAGEMENT SYSTEM</span></div></div>
          <div className="login-intro">
            <span className="eyebrow">OTURUM DOĞRULAMA</span>
            <h1>Rol bilgisi doğrulanamadı.</h1>
            <p>Giriş token'ında Admin veya Employee rolü bulunamadı. Lütfen tekrar giriş yapın veya backend JWT rol claim'ini kontrol edin.</p>
          </div>
          <button className="login-submit" onClick={() => { logout(); setAuthenticated(false); }}>Giriş ekranına dön</button>
        </section>
      </main>
    );
  }

  function signOut() {
    logout();
    setAuthenticated(false);
  }

  return (
    <div className="app-shell">
      <aside className={`sidebar ${mobileOpen ? "sidebar-open" : ""}`}>
        <div className="brand">
          <div className="brand-mark">A</div>
          <div className="brand-copy">
            <b>Attendance</b>
            <span>MANAGEMENT SYSTEM</span>
          </div>
        </div>

        <div className="nav-label">ÇALIŞMA ALANI</div>
        <nav className="navigation">
          {navigation.map(({ id, label, icon: Icon }) => (
            <button key={id}
              className={`nav-item ${page === id ? "selected" : ""}`}
              onClick={() => {
                setPage(id);
                setMobileOpen(false);
              }}>
              <Icon size={19} />
              <span>{label}</span>
              {page === id && <span className="nav-indicator" />}
            </button>
          ))}
        </nav>

        <div className="sidebar-bottom">
          <div className="sidebar-system">
            <span className="system-pulse" />
            <div><b>Sistem çevrimiçi</b><small>API bağlantısı</small></div>
          </div>
          <button className="profile-row" onClick={signOut}>
            <div className="profile-avatar">AD</div>
            <div className="profile-info"><b>Yönetici</b><small>Admin hesabı</small></div>
            <LogOut size={17} />
          </button>
        </div>
      </aside>

      {mobileOpen && <div className="mobile-overlay" onClick={() => setMobileOpen(false)} />}

      <main className="main-area">
        <header className="topbar">
          <div className="topbar-left">
            <button className="mobile-menu" onClick={() => setMobileOpen(!mobileOpen)}>
              <Menu size={21} />
            </button>
            <div className="breadcrumb">
              <span>Yönetim</span><b>/</b><strong>{pageTitles[page]}</strong>
            </div>
          </div>

          <div className="topbar-actions">
            <div className={`connection-status ${error ? "connection-warning" : ""}`}><i /> {error ? "Bağlantıyı kontrol edin" : "Sistem aktif"}</div>
            <button className="icon-button refresh-top" onClick={refresh} title="Verileri yenile">
              <RefreshCw size={17} className={loading ? "spin" : ""} />
            </button>
          </div>
        </header>

        <div className="page-content">
          <div className="page-heading">
            <div>
              <div className="eyebrow">ATTENDANCE SYSTEM <span>/</span> YÖNETİM</div>
              <h1>{pageTitles[page]}</h1>
              <p>Personel ve şirket devam süreçlerinizi tek merkezden yönetin.</p>
            </div>
            <button className="outline-button" onClick={refresh} disabled={loading}>
              <RefreshCw size={16} className={loading ? "spin" : ""} />
              Yenile
            </button>
          </div>

          {error && <div className="notice"><AlertCircle size={18} />{error}</div>}

          {page === "dashboard" && (
            <>
              <section className="hero-banner">
                <div className="hero-content">
                  <span>YÖNETİM MERKEZİ</span>
                  <h2>Merhaba, Yönetici <span>✦</span></h2>
                  <p>Şirketinizin günlük operasyonlarını ve personel süreçlerini takip edin.</p>
                </div>
                <div className="hero-art"><Building2 size={43} /></div>
                <div className="hero-glow" />
              </section>

              <div className="stats-grid">
                <StatCard icon={Users} label="Toplam personel"
                  value={data.employees.length} note="Kayıtlı personel" tone="blue" />
                <StatCard icon={UserCheck} label="Aktif personel"
                  value={activeCount} note="Aktif çalışanlar" tone="green" />
                <StatCard icon={Clock3} label="Devam kayıtları"
                  value={data.attendance.length} note="Toplam kayıt" tone="amber" />
                <StatCard icon={CalendarDays} label="İzin talepleri"
                  value={data.leaves.length} note="Toplam talep" tone="violet" />
              </div>

              <div className="dashboard-layout">
                <Panel title="Son personeller"
                  subtitle="Sisteme kayıtlı son personeller"
                  action={<button className="text-action" onClick={() => setPage("employees")}>Tümünü görüntüle <ArrowUpRight size={15} /></button>}>
                  <EmployeeTable employees={data.employees.slice(0, 5)} compact />
                </Panel>

                <div className="overview-column">
                  <button type="button" className="overview-card overview-card-button" onClick={() => setPage("employees")}>
                    <div className="overview-icon green"><TrendingUp size={20} /></div>
                    <div><span>Personel durumu</span><b>{activeCount} aktif personel</b><small>Toplam {data.employees.length} kayıt</small></div>
                  </button>
                  <button type="button" className="overview-card overview-card-button" onClick={() => setPage("leaves")}>
                    <div className="overview-icon amber"><CalendarCheck size={20} /></div>
                    <div><span>İzin yönetimi</span><b>{data.leaves.length} izin kaydı</b><small>İzin taleplerini görüntüleyin</small></div>
                  </button>
                  <button type="button" className="overview-card overview-card-button" onClick={() => setPage("attendance")}>
                    <div className="overview-icon blue"><Activity size={20} /></div>
                    <div><span>Devam takibi</span><b>{data.attendance.length} devam kaydı</b><small>Devam hareketlerini takip edin</small></div>
                  </button>
                </div>
              </div>
            </>
          )}

          {page === "employees" && (
            <Panel
              title="Personel listesi"
              subtitle={`${filteredEmployees.length} personel görüntüleniyor`}
              action={
                <button className="primary-button add-button" onClick={() => setModalOpen(true)}>
                  <Plus size={17} /> Yeni personel
                </button>
              }>
              <div className="table-toolbar">
                <div className="search-box">
                  <Search size={17} />
                  <input placeholder="İsim veya sicil numarası ara..."
                    value={search} onChange={e => setSearch(e.target.value)} />
                  {search && <button onClick={() => setSearch("")}><X size={15} /></button>}
                </div>

                <div className="filter-select">
                  <Filter size={15} />
                  <select value={filter} onChange={e => setFilter(e.target.value)}>
                    <option value="all">Tüm personeller</option>
                    <option value="active">Aktif personeller</option>
                    <option value="inactive">Pasif personeller</option>
                  </select>
                  <ChevronDown size={14} />
                </div>
              </div>

              <EmployeeTable
  employees={filteredEmployees}
  onView={viewEmployee}
  onEdit={setEditEmployee}
  onDeactivate={person => changeEmployeeStatus(person, "deactivate")}
  onReactivate={person => changeEmployeeStatus(person, "reactivate")}
  onResetPassword={setPasswordEmployee}
/>
            <div className="pagination-controls">
  <span>
    Sayfa {pagination.employees.page} /{" "}
    {Math.max(1, Math.ceil(
      pagination.employees.total / pagination.employees.pageSize
    ))}
    {" · "}Toplam {pagination.employees.total} personel
  </span>

  <div>
    <button
      type="button"
      disabled={pagination.employees.page <= 1 || loading}
      onClick={() => loadPage("employees", pagination.employees.page - 1)}
    >
      Önceki
    </button>

    <button
      type="button"
      disabled={
        pagination.employees.page >= Math.ceil(
          pagination.employees.total / pagination.employees.pageSize
        ) || loading
      }
      onClick={() => loadPage("employees", pagination.employees.page + 1)}
    >
      Sonraki
    </button>
  </div>
</div>
            </Panel>
          )}

          {page === "attendance" && (
            <Panel title="Devam kayıtları" subtitle={`${filteredAttendance.length} kayıt görüntüleniyor`}>
              <div className="attendance-panel-actions"><button type="button" className="primary-button" onClick={() => { setAttendanceFormRecord(null); setAttendanceFormOpen(true); }}><Plus size={16}/> Yeni devam kaydı</button></div>
              <div className="table-toolbar filter-toolbar">
                <div className="filter-select">
                  <Users size={15}/>
                  <select value={attendanceEmployee} onChange={e=>setAttendanceEmployee(e.target.value)}>
                    <option value="all">Tüm personeller</option>
                    {data.employees.map(p=><option key={p.id} value={String(p.id)}>{getName(p)} · {p.code}</option>)}
                  </select><ChevronDown size={14}/>
                </div>
                <label className="date-filter"><span>Başlangıç</span><input type="date" value={attendanceFrom} onChange={e=>setAttendanceFrom(e.target.value)}/></label>
                <label className="date-filter"><span>Bitiş</span><input type="date" value={attendanceTo} onChange={e=>setAttendanceTo(e.target.value)}/></label>
                <button className="cancel-button filter-clear" onClick={()=>{setAttendanceEmployee("all");setAttendanceFrom("");setAttendanceTo("");}}>Filtreleri temizle</button>
              </div>
              <GenericTable data={filteredAttendance} kind="attendance" employees={data.employees} onEditAttendance={record => { setAttendanceFormRecord(record); setAttendanceFormOpen(true); }}/>
              <div className="pagination-controls">
  <span>
    Sayfa {pagination.attendance.page} / {Math.max(
      1,
      Math.ceil(
        pagination.attendance.total / pagination.attendance.pageSize
      )
    )}
    {" · "}Toplam {pagination.attendance.total} kayıt
  </span>

  <div>
    <button
      type="button"
      disabled={pagination.attendance.page <= 1 || loading}
      onClick={() =>
        loadPage("attendance", pagination.attendance.page - 1)
      }
    >
      Önceki
    </button>

    <button
      type="button"
      disabled={
        pagination.attendance.page >= Math.ceil(
          pagination.attendance.total / pagination.attendance.pageSize
        ) || loading
      }
      onClick={() =>
        loadPage("attendance", pagination.attendance.page + 1)
      }
    >
      Sonraki
    </button>
  </div>
</div>
            </Panel>
          )}

          {page === "leaves" && (
            <Panel title="İzin talepleri" subtitle={`${filteredLeaves.length} talep görüntüleniyor`}>
              <div className="table-toolbar filter-toolbar">
                <div className="filter-select">
                  <Filter size={15}/>
                  <select value={leaveStatus} onChange={e=>setLeaveStatus(e.target.value)}>
                    <option value="all">Tüm durumlar</option><option value="pending">Bekleyen</option>
                    <option value="approved">Onaylanan</option><option value="rejected">Reddedilen</option><option value="cancelled">İptal edilen</option>
                  </select><ChevronDown size={14}/>
                </div>
                <div className="filter-select">
                  <Users size={15}/>
                  <select value={leaveEmployee} onChange={e=>setLeaveEmployee(e.target.value)}>
                    <option value="all">Tüm personeller</option>
                    {data.employees.map(p=><option key={p.id} value={String(p.id)}>{getName(p)} · {p.code}</option>)}
                  </select><ChevronDown size={14}/>
                </div>
                <button className="cancel-button filter-clear" onClick={()=>{setLeaveStatus("all");setLeaveEmployee("all");}}>Filtreleri temizle</button>
              </div>
              <GenericTable data={filteredLeaves} kind="leaves" employees={data.employees}
                onApprove={id=>decideLeave(id,"approve")} onReject={id=>decideLeave(id,"reject")} busyId={leaveBusyId}/>
              <div className="pagination-controls">
  <span>
    Sayfa {pagination.leaves.page} / {Math.max(
      1,
      Math.ceil(
        pagination.leaves.total / pagination.leaves.pageSize
      )
    )}
    {" · "}Toplam {pagination.leaves.total} kayıt
  </span>

  <div>
    <button
      type="button"
      disabled={pagination.leaves.page <= 1 || loading}
      onClick={() =>
        loadPage("leaves", pagination.leaves.page - 1)
      }
    >
      Önceki
    </button>

    <button
      type="button"
      disabled={
        pagination.leaves.page >= Math.ceil(
          pagination.leaves.total / pagination.leaves.pageSize
        ) || loading
      }
      onClick={() =>
        loadPage("leaves", pagination.leaves.page + 1)
      }
    >
      Sonraki
    </button>
  </div>
</div>
            </Panel>
          )}

          {page === "reports" && (
            <Panel title="Rapor merkezi" subtitle="Devam, eksik devam ve fazla mesai raporları">
              <div className="report-toolbar">
                <label className="report-field"><span>Rapor türü</span><select value={reportType} onChange={e=>setReportType(e.target.value)}>
                  <option value="attendance">Devam raporu</option>
                  <option value="missing">Eksik devam raporu</option>
                  <option value="overtime">Fazla mesai raporu</option>
                </select></label>
                <label className="report-field">
  <span>Personel</span>
  <select
    value={reportEmployee}
    onChange={e => setReportEmployee(e.target.value)}
  >
    <option value="all">Tüm personeller</option>
    {data.employees.map(employee => (
      <option key={employee.id} value={employee.id}>
        {employee.firstName} {employee.lastName}
      </option>
    ))}
  </select>
</label>
                <label className="report-field"><span>Başlangıç tarihi</span><input type="date" value={reportFrom} onChange={e=>setReportFrom(e.target.value)}/></label>
                <label className="report-field"><span>Bitiş tarihi</span><input type="date" value={reportTo} onChange={e=>setReportTo(e.target.value)}/></label>
                <button className="primary-button" onClick={generateReport} disabled={reportLoading}>
                  <FileText size={16}/>{reportLoading?"Hazırlanıyor...":"Rapor oluştur"}
                </button>
              </div>
              {reportError&&<div className="form-error"><AlertCircle size={16}/>{reportError}</div>}
              {reportResult && <ReportTable result={reportResult}/>}
              {!reportResult && !reportLoading && !reportError && <EmptyState title="Rapor oluşturmaya hazır" detail="Rapor türünü ve tarih aralığını seçerek rapor oluşturabilirsiniz."/>}
            </Panel>
          )}

{["holidays", "schedule", "attendanceWindow", "settings"].includes(page) && (
  <AdminConfigurationPage
    page={page}
    employees={data.employees}
    attendance={data.attendance}
    onRefresh={refresh}
  />
)}


          <footer className="page-footer">
            <span>© {new Date().getFullYear()} AttendanceSystem</span>
            <span>Yönetim Paneli <i /> Güvenli oturum</span>
          </footer>
        </div>
      </main>

      {attendanceFormOpen && <AttendanceFormModal employees={data.employees} record={attendanceFormRecord} onClose={() => setAttendanceFormOpen(false)} onSaved={refresh}/>}
      {modalOpen && (
        <EmployeeModal
          onClose={() => setModalOpen(false)}
          onCreated={refresh}
        />
      )}
      {detailsEmployee && (
  <EmployeeDetailsModal
    employee={detailsEmployee}
    onClose={() => setDetailsEmployee(null)}
    onSaved={refresh}
  />
)}

{editEmployee && (
  <EditEmployeeModal
    employee={editEmployee}
    onClose={() => setEditEmployee(null)}
    onSaved={refresh}
  />
)}

{passwordEmployee && (
  <ResetEmployeePasswordModal
    employee={passwordEmployee}
    onClose={() => setPasswordEmployee(null)}
  />
)}
    </div>
  );
}