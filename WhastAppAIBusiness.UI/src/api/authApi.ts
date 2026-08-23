import axiosClient from "./axiosClient";
import type { LoginRequest, LoginResponse } from "../types/auth";

export async function login(payload: LoginRequest) {
  const response = await axiosClient.post<LoginResponse>("/api/Auth/login", payload);
  return response.data;
}
