import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService, LoginRequest } from '../../services/auth';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './login.html',
  styleUrls: ['./login.css']
})
export class LoginComponent {
  email: string = '';
  password: string = '';
  isLoading: boolean = false;
  errorMessage: string = '';

  constructor(
    private router: Router,
    private authService: AuthService
  ) {}

  onLogin() {
    this.isLoading = true;
    this.errorMessage = '';

    const loginRequest: LoginRequest = {
      email: this.email,
      password: this.password
    };

    this.authService.login(loginRequest).subscribe({
      next: (response) => {
        this.isLoading = false;
        
        if (response.success && response.token) {
          // Store the JWT token
          this.authService.setToken(response.token);
          
          // Extract user role from token and route accordingly
          const userRole = this.extractRoleFromToken(response.token);
          this.routeBasedOnRole(userRole);
        } else {
          this.errorMessage = response.message || 'Login failed';
        }
      },
      error: (error) => {
        this.isLoading = false;
        console.error('Login error:', error);
        this.errorMessage = 'Login failed. Please check your credentials and try again.';
      }
    });
  }

  private extractRoleFromToken(token: string): string {
    try {
      // Manual JWT decode - get the payload (second part)
      const parts = token.split('.');
      if (parts.length !== 3) {
        throw new Error('Invalid JWT token format');
      }
      
      // Decode the payload (base64url)
      const payload = parts[1];
      const decodedPayload = atob(payload.replace(/-/g, '+').replace(/_/g, '/'));
      const parsedPayload = JSON.parse(decodedPayload);
      
      console.log('JWT Payload for role extraction:', parsedPayload); // Debug log
      
      // Extract role from the full claim URI (same as in dashboard component)
      const role = parsedPayload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || 
                   parsedPayload.role || parsedPayload.Role || 'User';
      
      console.log('Extracted role:', role); // Debug log
      
      return role;
    } catch (error) {
      console.error('Error extracting role from token:', error);
      return 'User'; // Default to User role
    }
  }

  private routeBasedOnRole(role: string) {
    const roleLower = role.toLowerCase();
    if (roleLower === 'admin' || roleLower === 'superadmin') {
      this.router.navigate(['/admindashboard']);
    } else {
      this.router.navigate(['/userdashboard']);
    }
  }

  goToRegister() {
    this.router.navigate(['/register']);
  }
}