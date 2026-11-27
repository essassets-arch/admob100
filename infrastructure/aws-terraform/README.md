# InkClash (`#001`) — AWS Cloud Production Infrastructure (Terraform)

Provisioning footprint follows **Option A** from the approved Master Implementation Plan:
- **Primary Region:** `ap-south-1` (Mumbai) with multi-AZ VPC, ECS Fargate auto-scaling (`2..20` tasks), Aurora PostgreSQL 16 Serverless v2 Multi-AZ (KMS encrypted, 14-day PITR backups), and ElastiCache Valkey 8 Multi-AZ (in-transit + at-rest encrypted).
- **Global Edge:** Amazon CloudFront (`PriceClass_All`) + Private S3 (`Origin Access Control`) for zero-downtime Unity Addressables OTA bundles, protected by Regional AWS WAFv2 rate limiting & AWS Managed Rules on the ALB.
- **Push Notifications & Sonic Brand:** Amazon SNS topic + APNs (`brand_notify.caf`) / FCM (`emperor_duel_alerts` -> `res/raw/brand_notify.wav`) delivery architecture.
- **Multi-Region Expansion Ready:** Replicate this root module with `aws_region = "us-east-1"` and `aws_region = "eu-central-1"` when global $1M UA scales past soft launch.

## Deployment Commands
```bash
cd infrastructure/aws-terraform
terraform init
terraform plan -var="environment=staging" -var="api_image_uri=<ecr-uri>"
terraform apply -var="environment=staging" -var="api_image_uri=<ecr-uri>"
```
