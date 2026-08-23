import axios, { AxiosError } from "axios";
import { clearAuthSession, getAuthToken } from "../utils/authStorage";

const axiosClient = axios.create({
  baseURL: "http://localhost:5191",
  headers: {
    "Content-Type": "application/json",
  },
});

axiosClient.interceptors.request.use((config) => {
  const token = getAuthToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

axiosClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    if (error.response?.status === 401) {
      clearAuthSession();
      window.location.href = "/admin/login";
    }

    return Promise.reject(error);
  },
);

export function getApiErrorMessage(error: unknown, fallback = "Something went wrong.") {
  if (axios.isAxiosError(error)) {
    const data = error.response?.data as
      | string
      | { message?: string; title?: string; error?: string; errors?: Record<string, string[]> }
      | undefined;

    if (typeof data === "string") return data;
    if (data?.message && data?.error) return `${data.message} ${data.error}`;
    if (data?.message) return data.message;
    if (data?.title) return data.title;
    if (data?.errors) {
      const firstError = Object.values(data.errors).flat()[0];
      if (firstError) return firstError;
    }
    if (error.response?.status === 403) return "You do not have permission to perform this action.";
  }

  return fallback;
}

export default axiosClient;
