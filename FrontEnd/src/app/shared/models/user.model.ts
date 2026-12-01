// Mirrors AdminUserDTO from AdminService
export interface AdminUser {
  userId: string;
  name: string;
  email: string;
  phoneNo: string;
  isActive: boolean;
  createdAt: string;
}

// Mirrors AdminUserDetailDTO
export interface AdminUserDetail {
  userId: string;
  name: string;
  email: string;
  phoneNo: string;
  isActive: boolean;
  createdAt: string;
}
