# ESS Unified AWS `ap-south-1` (Mumbai) Terraform Stack

Consolidates legacy `infrastructure/aws-terraform/` and `infrastructure/carrom-terraform/` into **ONE shared VPC, Aurora PostgreSQL cluster, ElastiCache Valkey cluster, S3+CloudFront CDN, AWS WAFv2, and Secrets Manager** hosting:
- `ess-super-admin` (`:3300`) — ONE AWS Master Super Admin Control Plane for all 100 games
- `ess-platform-core-api` (`:4250`) — Shared Auth, Scoped RBAC, Double-Entry Ledger, Live Game Bible, AdMob Policy, Daily Hooks & Global Audio/Meme Approval Vault
- `pod-nonogram-001` (`:4200`) — Fault-isolated InkClash Nonogram `1v1`/`2v2` real-time WS pod
- `pod-carrom-021` (`:4201`) — Fault-isolated Carrom Clash 240Hz `1v1`/`2v2` real-time WS pod

> **Zero Secrets in Git:** Master DB passwords and JWT/HMAC keys are provisioned exclusively in AWS Secrets Manager (`ess/<env>/platform-core/runtime-secrets`).
