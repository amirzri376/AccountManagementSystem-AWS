import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth';

interface UserProfile {
  id: number;
  email: string;
  username: string;
  firstName: string;
  lastName: string;
  role: string;
  createdAt: string;
  isActive: boolean;
  oktaUserId: string;
}

@Component({
  selector: 'app-user-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.html',
  styleUrls: ['./dashboard.css']
})
export class UserDashboardComponent implements OnInit {
  userProfile: UserProfile | null = null;
  isLoading: boolean = true;
  errorMessage: string = '';
  profilePictureUrl: string = '';
  isUploading: boolean = false;

  constructor(
    private authService: AuthService,
    private router: Router
  ) {}

  ngOnInit() {
    this.loadUserProfile();
    this.loadCurrentProfilePicture();
  }

  private loadUserProfile() {
    this.isLoading = true;
    this.errorMessage = '';

    try {
      // Extract user info from JWT token
      const token = this.authService.getToken();
      if (token) {
        this.userProfile = this.extractUserFromToken(token);
        this.isLoading = false;
      } else {
        this.errorMessage = 'No authentication token found';
        this.isLoading = false;
      }
    } catch (error) {
      this.isLoading = false;
      this.errorMessage = 'Failed to load user profile';
      console.error('Error loading user profile:', error);
    }
  }

  private loadCurrentProfilePicture() {
    if (!this.userProfile) return;

    console.log('Loading current profile picture for user:', this.userProfile.id);
    
    this.authService.getCurrentProfilePicture(this.userProfile.id.toString()).subscribe({
      next: (response) => {
        console.log('Current profile picture response:', response);
        if (response.success && response.hasProfilePicture) {
          this.profilePictureUrl = response.profilePictureUrl;
          console.log('Loaded existing profile picture:', this.profilePictureUrl);
        } else {
          console.log('No existing profile picture found');
        }
      },
      error: (error) => {
        console.error('Error loading current profile picture:', error);
      }
    });
  }

  private extractUserFromToken(token: string): UserProfile {
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      console.log('JWT Payload:', payload); // Debug log
      
      // Extract user ID from the full claim URI
      const userId = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'] || 
                    payload.nameid || payload.userId || payload.user_service_user_id;
      console.log('Extracted User ID:', userId); // Debug log
      
      // Extract email from the full claim URI
      const email = payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress'] || 
                   payload.email || payload.Email || '';
      console.log('Extracted Email:', email); // Debug log
      
      // Extract role from the full claim URI
      const role = payload['http://schemas.microsoft.com/ws/2008/06/identity/claims/role'] || 
                  payload.role || payload.Role || 'User';
      console.log('Extracted Role:', role); // Debug log
      
      return {
        id: parseInt(userId) || 0,
        email: email,
        username: payload.username || payload.preferred_username || '',
        firstName: payload.first_name || payload.given_name || payload.firstName || '',
        lastName: payload.last_name || payload.family_name || payload.lastName || '',
        role: role,
        createdAt: new Date(payload.iat * 1000).toISOString(),
        isActive: true,
        oktaUserId: payload.okta_user_id || payload.sub || ''
      };
    } catch (error) {
      console.error('Error extracting user from token:', error);
      throw error;
    }
  }

  onFileSelected(event: any) {
    const file = event.target.files[0];
    if (file) {
      this.uploadProfilePicture(file);
    }
  }

  private uploadProfilePicture(file: File) {
    this.isUploading = true;
    this.errorMessage = '';

    if (!this.userProfile) {
      this.errorMessage = 'User profile not loaded';
      this.isUploading = false;
      return;
    }

    // Get presigned upload URL from backend
    this.authService.getProfilePictureUploadUrl(
      this.userProfile.id.toString(),
      file.name,
      file.type,
      file.size
    ).subscribe({
      next: (response) => {
        if (response.success) {
          // Upload file directly to S3 using presigned URL
          this.uploadToS3(file, response.uploadUrl);
        } else {
          this.errorMessage = response.message || 'Failed to get upload URL';
          this.isUploading = false;
        }
      },
      error: (error) => {
        this.isUploading = false;
        this.errorMessage = 'Failed to get upload URL';
        console.error('Error getting upload URL:', error);
      }
    });
  }

  private uploadToS3(file: File, uploadUrl: string) {
    console.log('Uploading to S3:', { fileName: file.name, fileSize: file.size, fileType: file.type });
    console.log('Upload URL:', uploadUrl);
    
    // Upload file directly to S3
    fetch(uploadUrl, {
      method: 'PUT',
      body: file,
      headers: {
        'Content-Type': file.type,
        'x-amz-server-side-encryption': 'AES256'
      }
    }).then(response => {
      console.log('S3 upload response:', { status: response.status, statusText: response.statusText });
      
      if (response.ok) {
        console.log('S3 upload successful, getting download URL...');
        // Upload successful, get download URL to display the image
        this.getProfilePictureDownloadUrl(file.name);
      } else {
        this.errorMessage = `Failed to upload file to S3: ${response.status} ${response.statusText}`;
        this.isUploading = false;
        console.error('S3 upload failed:', response.status, response.statusText);
      }
    }).catch(error => {
      this.errorMessage = `Upload failed: ${error.message}`;
      this.isUploading = false;
      console.error('S3 upload error:', error);
    });
  }

  private getProfilePictureDownloadUrl(fileName: string) {
    if (!this.userProfile) return;

    console.log('Getting download URL for:', { userId: this.userProfile.id, fileName });
    
    this.authService.getProfilePictureDownloadUrl(
      this.userProfile.id.toString(),
      fileName
    ).subscribe({
      next: (response) => {
        console.log('Download URL response:', response);
        if (response.success) {
          this.profilePictureUrl = response.downloadUrl;
          console.log('Profile picture uploaded successfully:', fileName);
          
          // Save the profile picture URL to the database
          this.saveProfilePictureUrlToDatabase(response.downloadUrl);
        } else {
          this.isUploading = false;
          this.errorMessage = `Failed to get download URL: ${response.message || 'Unknown error'}`;
          console.error('Download URL failed:', response);
        }
      },
      error: (error) => {
        this.isUploading = false;
        this.errorMessage = `Failed to get download URL: ${error.message || 'Network error'}`;
        console.error('Error getting download URL:', error);
      }
    });
  }

  private saveProfilePictureUrlToDatabase(profilePictureUrl: string) {
    if (!this.userProfile) return;

    console.log('Saving profile picture URL to database:', profilePictureUrl);
    
    this.authService.updateProfilePictureUrl(
      this.userProfile.id.toString(),
      profilePictureUrl
    ).subscribe({
      next: (response) => {
        console.log('Profile picture URL saved to database:', response);
        this.isUploading = false;
      },
      error: (error) => {
        console.error('Error saving profile picture URL to database:', error);
        this.isUploading = false;
        // Don't show error to user as the upload was successful, just the database save failed
      }
    });
  }

  onLogout() {
    const token = this.authService.getToken();
    if (token) {
      this.authService.logout(token).subscribe({
        next: (response) => {
          this.authService.removeToken();
          this.router.navigate(['/login']);
        },
        error: (error) => {
          console.error('Logout error:', error);
          // Still redirect to login even if logout fails
          this.authService.removeToken();
          this.router.navigate(['/login']);
        }
      });
    } else {
      // No token, just redirect to login
      this.router.navigate(['/login']);
    }
  }

  formatDate(dateString: string): string {
    return new Date(dateString).toLocaleDateString();
  }

  getRoleDisplayName(role: string): string {
    return role.charAt(0).toUpperCase() + role.slice(1).toLowerCase();
  }
}
