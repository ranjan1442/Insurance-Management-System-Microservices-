// Mirrors LoginDTO from AuthService.Application.DTOs
export interface LoginRequest {
  emailId: string;
  password: string;
}

// Mirrors AuthResponseDTO — AuthService returns PascalCase (PropertyNamingPolicy = null)
export interface AuthResponse {
  AccessToken: string;
  RefreshToken: string;
  Expiry: string;
  Email: string;
  Role: string;
}

// ApiResponse wrapper for AuthService (PascalCase)
export interface ApiResponse<T> {
  Success: boolean;
  Data: T;
  Message: string;
  Errors: string[] | null;
}

// ApiResponse wrapper for AdminService (camelCase — default .NET serialization)
export interface AdminApiResponse<T> {
  success: boolean;
  data: T;
  message: string;
  errors: string[] | null;
}

// User profile from GET /api/user/profile  (AuthService returns PascalCase)
export interface UserProfile {
  Name: string;
  Email: string;
  PhoneNo: string;
}
