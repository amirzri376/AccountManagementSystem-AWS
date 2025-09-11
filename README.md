# Account Management System - AWS

A microservices-based account management system built with .NET 8, Angular, and AWS services.

## 🏗️ Architecture

This project follows a **microservices architecture** with the following components:

### Backend Services
- **AuthService**: Handles user authentication, registration, and JWT token generation
- **UserService**: Manages user profiles, profile pictures, and user data operations
- **Shared**: Common DTOs, events, and interfaces used across services

### Frontend
- **Angular Application**: Modern web interface for user management, authentication, and profile management

### Infrastructure and AWS Services
- **AWS Lambda**: Serverless compute for backend services
- **AWS API Gateway**: REST API endpoints
- **AWS S3**: Profile picture storage
- **AWS SNS**: Event-driven communication between services
- **AWS RDS**: SQL Server databases for data persistence
- **CloudFormation**: Infrastructure as Code

## 🛠️ Technology Stack

### Backend
- **.NET 8**: Core framework
- **ASP.NET Core**: Web API framework
- **Entity Framework Core**: ORM with SQL Server
- **AWS Lambda**: Serverless compute
- **AWS SDK for .NET**: AWS service integration
- **JWT**: Authentication tokens
- **BCrypt.Net-Next**: Password hashing

### Frontend
- **Angular 17**: Frontend framework
- **TypeScript**: Programming language
- **Angular Material**: UI components
- **RxJS**: Reactive programming

## 📁 Project Structure

```
AccountManagementSystem-AWS/
├── services/
│   ├── AuthService/
│   │   └── AuthService.Lambda/          # Authentication microservice
│   └── UserService/
│       └── UserService.Lambda/          # User management microservice
├── shared/
│   └── AccountManagement.Shared/        # Shared DTOs and events
├── account-management-frontend/         # Angular frontend application
├── s3-bucket-policy.json               # S3 bucket policy
├── s3-cors-policy.json                 # S3 CORS configuration
└── README.md                           # This file
```

## 🚀 Features

### Authentication & Authorization
- User registration with email validation
- Secure login with JWT tokens
- Role-based access control (User, Admin)
- Password hashing with BCrypt

### User Management
- User profile management
- Profile picture upload to S3
- Admin dashboard for user management
- User role management

### Profile Pictures
- Secure S3 upload with presigned URLs
- Profile picture persistence
- Image management and display

## 🔧 Development Setup

### Prerequisites
- .NET 8 SDK
- Node.js 18+
- Angular CLI
- AWS CLI configured
- SQL Server (AWS RDS)

### Backend Setup
1. Navigate to service directory:
   ```bash
   cd services/AuthService/AuthService.Lambda
   cd services/UserService/UserService.Lambda
   ```

2. Restore packages:
   ```bash
   dotnet restore
   ```

3. Update database:
   ```bash
   dotnet ef database update
   ```

4. Deploy to AWS:
   ```bash
   .\dev.ps1
   ```

### Frontend Setup
1. Navigate to frontend directory:
   ```bash
   cd account-management-frontend
   ```

2. Install dependencies:
   ```bash
   npm install
   ```

3. Start development server:
   ```bash
   ng serve
   ```

## 🔐 Configuration

### Environment Variables

The application uses environment variables for secure configuration. **Never hardcode sensitive information in source code.**

#### Required Environment Variables:

**AWS Configuration:**
```bash
AWS_ACCESS_KEY_ID=your_aws_access_key_id
AWS_SECRET_ACCESS_KEY=your_aws_secret_access_key
AWS_REGION=eu-north-1
```

**Database Configuration:**
```bash
ConnectionStrings__DefaultConnection=Server=your_rds_endpoint,1433;Database=YourDatabase;User Id=admin;Password=your_password;TrustServerCertificate=true;
```

**JWT Configuration:**
```bash
JWT__SecretKey=your_jwt_secret_key_at_least_32_characters_long
JWT__Issuer=AuthService
JWT__Audience=AccountManagementSystem
JWT__ExpiryMinutes=60
```

**SNS Configuration:**
```bash
AWS__SNS__UserEventsTopicArn=arn:aws:sns:eu-north-1:your_account_id:user-events-dev
```

**S3 Configuration:**
```bash
AWS__S3__BucketName=account-management-profile-pictures-dev
```

#### Setting Environment Variables:

**For Local Development:**
- Create `appsettings.Development.json` files (use template files as reference)
- Never commit these files to version control

**For AWS Lambda:**
- Set environment variables in AWS Lambda console
- Use IAM roles for AWS service access (recommended)

### Configuration Files
- `appsettings.json`: Production settings
- `appsettings.Development.template.json`: Template for development settings
- `template.yaml`: SAM template for AWS deployment

## 📊 Database Schema

### AuthService Database
- **AuthUsers**: User authentication data
- **UserSessions**: Active user sessions

### UserService Database
- **Users**: User profile information
- **ProfilePictures**: Profile picture metadata

## 🔄 Microservices Communication

The system uses **event-driven architecture** with AWS SNS:

1. **User Registration**: AuthService → SNS → UserService
2. **Profile Updates**: UserService → SNS → AuthService (if needed)

## 🚀 Deployment

### AWS Deployment
Each service is deployed using AWS SAM:

```bash
# Deploy AuthService
cd services/AuthService/AuthService.Lambda
.\dev.ps1

# Deploy UserService
cd services/UserService/UserService.Lambda
.\dev.ps1
```

## 📝 API Endpoints

### AuthService
- `POST /auth/register` - User registration
- `POST /auth/login` - User login
- `POST /auth/logout` - User logout

### UserService
- `GET /api/users/getusers` - Get all users (Admin)
- `GET /api/users/profile-picture/upload-url` - Get S3 upload URL
- `GET /api/users/profile-picture/download-url/{userId}/{fileName}` - Get S3 download URL
- `GET /api/users/profile-picture/current/{userId}` - Get current profile picture
- `POST /api/users/profile-picture/update-url/{userId}` - Update profile picture URL

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Test thoroughly
5. Submit a pull request

## 📄 License

This project is licensed under the MIT License.

## 🆘 Support

For support and questions, please open an issue in the repository.
