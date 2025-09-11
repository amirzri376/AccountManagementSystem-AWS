# Setup Guide

## Prerequisites
- .NET 8 SDK
- Node.js 18+
- Angular CLI
- AWS CLI configured
- SQL Server (local or AWS RDS)

## Initial Setup

### 1. Clone the Repository
```bash
git clone <your-repo-url>
cd AccountManagementSystem-AWS
```

### 2. Configure AWS Credentials
```bash
aws configure
# Enter your AWS Access Key ID, Secret Access Key, and Region (eu-north-1)
```

### 3. Set Up Databases
Create two SQL Server databases:
- `AuthServiceDb` - for authentication service
- `UserServiceDb` - for user management service

### 4. Configure Development Settings

#### AuthService Configuration
1. Copy the template file:
   ```bash
   cp services/AuthService/AuthService.Lambda/appsettings.Development.template.json services/AuthService/AuthService.Lambda/appsettings.Development.json
   ```

2. Update `appsettings.Development.json` with your actual values:
   - Database connection string
   - JWT secret key (at least 32 characters)
   - AWS credentials
   - SNS topic ARN

#### UserService Configuration
1. Copy the template file:
   ```bash
   cp services/UserService/UserService.Lambda/appsettings.Development.template.json services/UserService/UserService.Lambda/appsettings.Development.json
   ```

2. Update `appsettings.Development.json` with your actual values:
   - Database connection string
   - AWS credentials
   - S3 bucket name
   - SNS topic ARN

### 5. Set Up S3 Bucket
```bash
# Create S3 bucket for profile pictures
aws s3 mb s3://account-management-profile-pictures-dev --region eu-north-1

# Apply CORS policy
aws s3api put-bucket-cors --bucket account-management-profile-pictures-dev --cors-configuration file://s3-cors-policy.json --region eu-north-1
```

### 6. Deploy Services
```bash
# Deploy AuthService
cd services/AuthService/AuthService.Lambda
.\dev.ps1

# Deploy UserService
cd services/UserService/UserService.Lambda
.\dev.ps1
```

### 7. Set Up Frontend
```bash
cd account-management-frontend
npm install
ng serve
```

## Development Workflow

1. Make changes to the code
2. Test locally
3. Deploy to AWS using `.\dev.ps1`
4. Test the deployed services
5. Commit and push changes

## Important Notes

- Never commit `appsettings.Development.json` files with real credentials
- Use the template files for new developers
- Update the README.md if you add new features
- Follow the microservices architecture principles
