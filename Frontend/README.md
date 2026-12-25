# AttendanceSystem Admin Frontend

Small React admin interface for the AttendanceSystem .NET API.

## Run locally
1. Install Node.js LTS.
2. Copy `.env.example` to `.env`.
3. Set `VITE_API_BASE_URL` to your running API address.
4. Open a terminal in this folder and run:

```bash
npm install
npm run dev
```

## Important API note
The endpoint paths and login token mapping in `src/api.js` are examples, not confirmed routes from your backend. Match them with your actual Swagger document before expecting data to load. If browser requests are blocked, allow the Vite origin (`http://localhost:5173`) in the API's CORS configuration.

This starter currently displays data from the API. Create, edit, approve and reject actions are not implemented yet.
