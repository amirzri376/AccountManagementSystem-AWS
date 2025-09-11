import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth';

interface User {
  id: number;
  email: string;
  username: string;
  firstName: string;
  lastName: string;
  createdAt: string;
  isActive: boolean;
  authUserId: string;
  role: string;
}

interface UsersResponse {
  success: boolean;
  count: number;
  users: User[];
}

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './admin.html',
  styleUrls: ['./admin.css']
})
export class AdminDashboardComponent implements OnInit {
  users: User[] = [];
  isLoading: boolean = false;
  errorMessage: string = '';
  successMessage: string = '';
  adminInfo: any = null;

  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit() {
    this.loadAdminInfo();
    this.loadUsers();
  }

  loadAdminInfo() {
    const token = this.authService.getToken();
    if (token) {
      try {
        // Extract admin info from JWT token
        const parts = token.split('.');
        if (parts.length === 3) {
          const payload = parts[1];
          const decodedPayload = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
          const parsedPayload = JSON.parse(decodedPayload);
          
          this.adminInfo = {
            firstName: parsedPayload.first_name || 'Admin',
            lastName: parsedPayload.last_name || 'User',
            email: parsedPayload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] || 'N/A',
            username: parsedPayload.username || 'N/A',
            role: parsedPayload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || 'Admin'
          };
        }
      } catch (error) {
        console.error('Error extracting admin info from token:', error);
      }
    }
  }

  loadUsers() {
    this.isLoading = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.authService.getUsers().subscribe({
      next: (response: UsersResponse) => {
        this.isLoading = false;
        
        if (response.success) {
          this.users = response.users;
          this.successMessage = `Loaded ${response.count} users successfully`;
        } else {
          this.errorMessage = 'Failed to load users';
        }
      },
      error: (error) => {
        this.isLoading = false;
        console.error('Error loading users:', error);
        this.errorMessage = 'Failed to load users. Please try again.';
      }
    });
  }

  refreshUsers() {
    this.loadUsers();
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleDateString();
  }

  getStatusClass(isActive: boolean): string {
    return isActive ? 'status-active' : 'status-inactive';
  }

  getStatusText(isActive: boolean): string {
    return isActive ? 'Active' : 'Inactive';
  }

  getRoleClass(role: string): string {
    const roleLower = role?.toLowerCase() || '';
    if (roleLower === 'admin') {
      return 'role-admin';
    } else if (roleLower === 'user') {
      return 'role-user';
    }
    return 'role-default';
  }

  logout() {
    const token = this.authService.getToken();
    if (token) {
      this.authService.logout(token).subscribe({
        next: (response) => {
          console.log('Logout successful:', response);
          this.authService.removeToken();
          this.router.navigate(['/login']);
        },
        error: (error) => {
          console.error('Logout error:', error);
          // Even if logout fails on server, clear local token and redirect
          this.authService.removeToken();
          this.router.navigate(['/login']);
        }
      });
    } else {
      // No token, just redirect
      this.router.navigate(['/login']);
    }
  }
}
