const BASE = (import.meta.env.VITE_API_BASE_URL || "").replace(/\/$/, "");
const TOKEN = "attendance_admin_token";
const REFRESH_TOKEN = "attendance_refresh_token";
let refreshInFlight = null;

export const endpoints = {
  login: "/auth/login",
  employees: "/admin/employees",
  attendance: "/admin/attendance",
  leaves: "/admin/leaves",
  me: "/me",
  myAttendance: "/me/attendance",
  myLeaves: "/me/leaves",
  checkIn: "/me/check-in",
  checkOut: "/me/check-out",
  reports: {
    attendance: "/admin/reports/attendance",
    missing: "/admin/reports/missing",
    overtime: "/admin/reports/overtime"
  }
};

export const getToken = () => localStorage.getItem(TOKEN);
export const getRefreshToken = () => localStorage.getItem(REFRESH_TOKEN);
export const logout = () => {
  localStorage.removeItem(TOKEN);
  localStorage.removeItem(REFRESH_TOKEN);
};

async function request(path, options = {}, allowRefresh = true) {
  if (!BASE) throw new Error(".env dosyasında VITE_API_BASE_URL ayarlanmamış.");

  const send = async () => {
    const headers = { Accept: "application/json", ...options.headers };
    if (options.body && !headers["Content-Type"]) headers["Content-Type"] = "application/json";
    const token = getToken();
    if (token) headers.Authorization = `Bearer ${token}`;
    try {
      return await fetch(`${BASE}${path}`, { ...options, headers });
    } catch {
      throw new Error("API sunucusuna bağlanılamadı. Backend'in çalıştığını kontrol edin.");
    }
  };

  let response = await send();
  if (response.status === 401 && allowRefresh && getRefreshToken() &&
      path !== "/auth/refresh" && path !== "/auth/login") {
    try {
      if (!refreshInFlight) {
        refreshInFlight = (async () => {
          const refreshed = await fetch(`${BASE}/auth/refresh`, {
            method: "POST",
            headers: { Accept: "application/json", "Content-Type": "application/json" },
            body: JSON.stringify({ refreshToken: getRefreshToken() })
          });
          if (!refreshed.ok) throw new Error("Oturumunuz sona erdi. Lütfen yeniden giriş yapın.");
          const tokens = await refreshed.json();
          if (!tokens?.accessToken) throw new Error("Oturum yenileme yanıtı geçersiz.");
          localStorage.setItem(TOKEN, tokens.accessToken);
          if (tokens.refreshToken) localStorage.setItem(REFRESH_TOKEN, tokens.refreshToken);
        })().finally(() => { refreshInFlight = null; });
      }
      await refreshInFlight;
      response = await send();
    } catch (error) {
      logout();
      throw error;
    }
  }

  const raw = await response.text();
  let data = null;
  try { data = raw ? JSON.parse(raw) : null; } catch { data = raw; }
  if (!response.ok) {
    const message = data?.detail || data?.title || data?.message || data?.code ||
      (data?.errors ? Object.values(data.errors).flat().join(" ") : null) ||
      `API hatası: ${response.status}`;
    throw new Error(typeof message === "string" ? message : `API hatası: ${response.status}`);
  }
  return data;
}

function queryString(values = {}) {
  const params = new URLSearchParams();
  Object.entries(values).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== "") {
      params.set(key, String(value));
    }
  });
  const query = params.toString();
  return query ? `?${query}` : "";
}

export async function login(credentials) {
  const data = await request(endpoints.login, {
    method: "POST",
    body: JSON.stringify(credentials)
  });
  const token = data?.accessToken;
  if (!token) throw new Error("Giriş yanıtında accessToken bulunamadı.");
  localStorage.setItem(TOKEN, token);
  if (data?.refreshToken) localStorage.setItem(REFRESH_TOKEN, data.refreshToken);
  else localStorage.removeItem(REFRESH_TOKEN);
  return data;
}

export const api = {
  employees: (params = {}) =>
    request(`${endpoints.employees}${queryString({ page: 1, pageSize: 100, ...params })}`),

  createEmployee: (employee) =>
    request(endpoints.employees, {
      method: "POST",
      body: JSON.stringify(employee)
    }),

  getEmployee: (id) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}`),

  updateEmployee: (id, employee) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}`, {
      method: "PATCH",
      body: JSON.stringify(employee)
    }),

  deactivateEmployee: (id) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}/deactivate`, {
      method: "POST"
    }),

  reactivateEmployee: (id) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}/reactivate`, {
      method: "POST"
    }),

  resetEmployeePassword: (id, newPassword) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}/reset-password`, {
      method: "POST",
      body: JSON.stringify({ newPassword })
    }),

    

  adjustEmployeeLeaveBalance: (id, adjustment) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}/leave-balance/adjust`, {
      method: "POST",
      body: JSON.stringify(adjustment)
    }),

  createAdminAttendance: (record) =>
    request(endpoints.attendance, {
      method: "POST",
      body: JSON.stringify(record)
    }),

  correctAttendance: (id, correction) =>
    request(`${endpoints.attendance}/${encodeURIComponent(id)}/correct`, {
      method: "POST",
      body: JSON.stringify(correction)
    }),

  holidays: (year) =>
    request(`/admin/holidays${queryString({ year })}`),

  createHoliday: (holiday) =>
    request("/admin/holidays", {
      method: "POST",
      body: JSON.stringify(holiday)
    }),

  updateHoliday: (id, holiday) =>
    request(`/admin/holidays/${encodeURIComponent(id)}`, {
      method: "PATCH",
      body: JSON.stringify(holiday)
    }),

  deleteHoliday: (id) =>
    request(`/admin/holidays/${encodeURIComponent(id)}`, {
      method: "DELETE"
    }),

  importHolidays: (holidays) =>
    request("/admin/holidays/import", {
      method: "POST",
      body: JSON.stringify(holidays)
    }),

  generateHolidays: (year, force = false) =>
    request(`/admin/holidays/generate${queryString({ year, force })}`, {
      method: "POST"
    }),

  workSchedule: () =>
    request("/admin/work-schedule"),

  createWorkSchedule: (schedule) =>
    request("/admin/work-schedule", {
      method: "POST",
      body: JSON.stringify(schedule)
    }),

  attendanceWindow: () =>
    request("/admin/attendance-window"),

  createAttendanceWindow: (windowData) =>
    request("/admin/attendance-window", {
      method: "POST",
      body: JSON.stringify(windowData)
    }),

  settings: () =>
    request("/admin/settings"),

  updateSettings: (settings) =>
    request("/admin/settings", {
      method: "PATCH",
      body: JSON.stringify(settings)
    }),


  attendance: (params = {}) =>
    request(`${endpoints.attendance}${queryString({ page: 1, pageSize: 100, ...params })}`),

  leaves: (params = {}) =>
    request(`${endpoints.leaves}${queryString({ page: 1, pageSize: 100, ...params })}`),

  approveLeave: (id) =>
    request(`${endpoints.leaves}/${encodeURIComponent(id)}/approve`, { method: "POST" }),

  rejectLeave: (id) =>
    request(`${endpoints.leaves}/${encodeURIComponent(id)}/reject`, { method: "POST" }),

  me: () => request(endpoints.me),

  changePassword: (credentials) => request("/auth/change-password", {
    method: "POST",
    body: JSON.stringify(credentials)
  }),

  logoutSession: async () => {
    const refreshToken = getRefreshToken();
    try {
      if (refreshToken) await request("/auth/logout", {
        method: "POST",
        body: JSON.stringify({ refreshToken })
      });
    } finally {
      logout();
    }
  },

  myAttendance: (params = {}) =>
    request(`${endpoints.myAttendance}${queryString(params)}`),

  myLeaves: () => request(endpoints.myLeaves),

  checkIn: () =>
    request(endpoints.checkIn, { method: "POST" }),

  checkOut: () =>
    request(endpoints.checkOut, { method: "POST" }),

  createMyLeave: (leave) =>
    request(endpoints.myLeaves, {
      method: "POST",
      body: JSON.stringify(leave)
    }),

  cancelMyLeave: (id) =>
    request(`${endpoints.myLeaves}/${encodeURIComponent(id)}`, { method: "DELETE" }),


  // Personel izin bakiyesi düzeltme
  adjustLeaveBalance: (id, adjustment) =>
    request(`${endpoints.employees}/${encodeURIComponent(id)}/leave-balance/adjust`, {
      method: "POST",
      body: JSON.stringify(adjustment)
    }),

  // Yönetici tarafından devam kaydı oluşturma
  createAttendance: (record) =>
    request(endpoints.attendance, {
      method: "POST",
      body: JSON.stringify(record)
    }),

  // Devam kaydını düzeltme
  correctAttendance: (id, correction) =>
    request(`${endpoints.attendance}/${encodeURIComponent(id)}/correct`, {
      method: "POST",
      body: JSON.stringify(correction)
    }),

  // Resmî tatiller
  holidays: (year) =>
    request(`/admin/holidays${queryString({ year })}`),

  createHoliday: (holiday) =>
    request("/admin/holidays", {
      method: "POST",
      body: JSON.stringify(holiday)
    }),

  updateHoliday: (id, holiday) =>
    request(`/admin/holidays/${encodeURIComponent(id)}`, {
      method: "PATCH",
      body: JSON.stringify(holiday)
    }),

  deleteHoliday: (id) =>
    request(`/admin/holidays/${encodeURIComponent(id)}`, {
      method: "DELETE"
    }),

  importHolidays: (holidays) =>
    request("/admin/holidays/import", {
      method: "POST",
      body: JSON.stringify(holidays)
    }),

  generateHolidays: (year, force = false) =>
    request(`/admin/holidays/generate${queryString({ year, force })}`, {
      method: "POST"
    }),

  // Çalışma takvimi
  workSchedule: () =>
    request("/admin/work-schedule"),

  createWorkSchedule: (schedule) =>
    request("/admin/work-schedule", {
      method: "POST",
      body: JSON.stringify(schedule)
    }),

  // Devam saat aralığı
  attendanceWindow: () =>
    request("/admin/attendance-window"),

  createAttendanceWindow: (windowSettings) =>
    request("/admin/attendance-window", {
      method: "POST",
      body: JSON.stringify(windowSettings)
    }),

  // Şirket ayarları
  settings: () =>
    request("/admin/settings"),

  updateSettings: (settings) =>
    request("/admin/settings", {
      method: "PATCH",
      body: JSON.stringify(settings)
    }),


  report: (type, { from, to, employeeIds = [] }) => {
    const path = endpoints.reports[type];
    if (!path) throw new Error("Geçersiz rapor türü.");

    return request(
      `${path}${queryString({
        from,
        to,
        employeeIds: employeeIds.length ? employeeIds.join(",") : undefined
      })}`
    );
  }
};
