import { AUTH_API_BASE_URL } from '../config/api';
import { createHttpClient } from '../lib/httpClient';
import type {
  ChangePasswordRequest,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  ResetPasswordRequest,
  UpdateOwnProfileRequest,
  UserProfileResponse,
} from '../types/auth';

const client = createHttpClient({
  baseURL: AUTH_API_BASE_URL,
  timeout: 15000,
  headers: {
    'Content-Type': 'application/json',
  },
});

export const authService = {
  async login(request: LoginRequest): Promise<LoginResponse> {
    const { data } = await client.post<LoginResponse>('/api/auth/login', request);
    return data;
  },

  async logout(): Promise<void> {
    await client.post('/api/auth/logout');
  },

  async me(): Promise<UserProfileResponse> {
    const { data } = await client.get<UserProfileResponse>('/api/auth/me');
    return data;
  },

  async updateMyProfile(request: UpdateOwnProfileRequest): Promise<UserProfileResponse> {
    const { data } = await client.patch<UserProfileResponse>('/api/auth/me', request);
    return data;
  },

  async changePassword(request: ChangePasswordRequest): Promise<void> {
    await client.post('/api/auth/change-password', request);
  },

  async forgotPassword(request: ForgotPasswordRequest): Promise<void> {
    await client.post('/api/auth/forgot-password', request);
  },

  async resetPassword(request: ResetPasswordRequest): Promise<void> {
    await client.post('/api/auth/reset-password', request);
  },
};
