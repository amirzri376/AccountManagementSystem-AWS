import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

// DTOs matching your backend
export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  success: boolean;
  message: string;
  token: string;
  refreshToken: string;
  redirectUrl: string;
}

export interface RegisterRequest {
  username: string;
  firstName: string;
  lastName: string;
  email: string;
  password: string;
}

export interface RegisterResponse {
  success: boolean;
  message: string;
  userId?: number;
}

export interface LogoutResponse {
  success: boolean;
  message: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly apiUrl = environment.apiUrl;
  private readonly userServiceApiUrl = environment.userServiceApiUrl;
  
  constructor(private http: HttpClient) {}

  /**
   * Login user - calls your /auth/login endpoint
   * Returns redirectUrl for Okta authentication
   */
  login(loginRequest: LoginRequest): Observable<LoginResponse> {
    const url = `${this.apiUrl}/auth/login`;
    
    return this.http.post<LoginResponse>(url, loginRequest, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Register new user - calls your /api/users/register endpoint
   */
  register(registerRequest: RegisterRequest): Observable<RegisterResponse> {
    const url = `${this.apiUrl}/auth/register`;
    
    return this.http.post<RegisterResponse>(url, registerRequest, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Logout user - calls your /auth/logout endpoint
   */
  logout(token: string): Observable<LogoutResponse> {
    const url = `${this.apiUrl}/auth/logout`;
    
    return this.http.post<LogoutResponse>(url, {}, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json',
        'Authorization': `Bearer ${token}`
      })
    });
  }


  /**
   * Get all users (admin function) - calls your /api/users/getusers endpoint
   */
  getUsers(): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/getusers`;
    
    return this.http.get(url, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Store token in localStorage
   */
  setToken(token: string): void {
    localStorage.setItem('authToken', token);
  }

  /**
   * Get token from localStorage
   */
  getToken(): string | null {
    return localStorage.getItem('authToken');
  }

  /**
   * Remove token from localStorage
   */
  removeToken(): void {
    localStorage.removeItem('authToken');
  }

  /**
   * Check if user is authenticated
   */
  isAuthenticated(): boolean {
    return this.getToken() !== null;
  }

  // Removed handleOktaCallback - no longer needed for local authentication

  /**
   * Get presigned upload URL for profile picture
   */
  getProfilePictureUploadUrl(userId: string, fileName: string, contentType: string, fileSize: number): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/profile-picture/upload-url`;
    
    return this.http.post(url, {
      userId: userId,
      fileName: fileName,
      contentType: contentType,
      fileSize: fileSize
    }, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Get presigned download URL for profile picture
   */
  getProfilePictureDownloadUrl(userId: string, fileName: string): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/profile-picture/download-url/${userId}/${fileName}`;
    
    return this.http.get(url, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Get current profile picture URL from database
   */
  getCurrentProfilePicture(userId: string): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/profile-picture/current/${userId}`;
    
    return this.http.get(url, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Update profile picture URL in database
   */
  updateProfilePictureUrl(userId: string, profilePictureUrl: string): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/profile-picture/update-url/${userId}`;
    
    return this.http.post(url, {
      profilePictureUrl: profilePictureUrl
    }, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Delete profile picture
   */
  deleteProfilePicture(userId: string, fileName: string): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/profile-picture/${userId}/${fileName}`;
    
    return this.http.delete(url, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * List user's profile pictures
   */
  listProfilePictures(userId: string): Observable<any> {
    const url = `${this.userServiceApiUrl}/api/users/profile-picture/list/${userId}`;
    
    return this.http.get(url, {
      headers: new HttpHeaders({
        'Content-Type': 'application/json'
      })
    });
  }
}