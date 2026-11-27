# Global S3 + CloudFront CDN for Zero-Downtime Unity Addressables OTA LiveOps + AWS WAF + SNS Brand Alerts

resource "aws_s3_bucket" "liveops_assets" {
  bucket = "${var.project_slug}-${var.environment}-liveops-assets"
}

resource "aws_s3_bucket_public_access_block" "liveops_assets" {
  bucket                  = aws_s3_bucket.liveops_assets.id
  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_s3_bucket_versioning" "liveops_assets" {
  bucket = aws_s3_bucket.liveops_assets.id
  versioning_configuration {
    status = "Enabled"
  }
}

resource "aws_cloudfront_origin_access_control" "liveops_oac" {
  name                              = "${var.project_slug}-${var.environment}-oac"
  origin_access_control_origin_type = "s3"
  signing_behavior                  = "always"
  signing_protocol                  = "sigv4"
}

resource "aws_cloudfront_distribution" "liveops_cdn" {
  enabled             = true
  comment             = "InkClash Global Unity Addressables OTA & Viral Share CDN"
  price_class         = "PriceClass_All"
  default_root_object = "catalog.json"

  origin {
    domain_name              = aws_s3_bucket.liveops_assets.bucket_regional_domain_name
    origin_id                = "s3-liveops-origin"
    origin_access_control_id = aws_cloudfront_origin_access_control.liveops_oac.id
  }

  default_cache_behavior {
    target_origin_id       = "s3-liveops-origin"
    viewer_protocol_policy = "redirect-to-https"
    allowed_methods        = ["GET", "HEAD", "OPTIONS"]
    cached_methods         = ["GET", "HEAD"]
    compress               = true
    forwarded_values {
      query_string = false
      cookies { forward = "none" }
    }
    min_ttl     = 60
    default_ttl = 3600
    max_ttl     = 86400
  }

  restrictions {
    geo_restriction { restriction_type = "none" }
  }

  viewer_certificate {
    cloudfront_default_certificate = true
  }
}

resource "aws_s3_bucket_policy" "liveops_oac_read" {
  bucket = aws_s3_bucket.liveops_assets.id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Sid       = "AllowCloudFrontServicePrincipalReadOnly"
      Effect    = "Allow"
      Principal = { Service = "cloudfront.amazonaws.com" }
      Action    = ["s3:GetObject"]
      Resource  = "${aws_s3_bucket.liveops_assets.arn}/*"
      Condition = {
        StringEquals = {
          "AWS:SourceArn" = aws_cloudfront_distribution.liveops_cdn.arn
        }
      }
    }]
  })
}

# AWS WAFv2 Regional Rate-Limit & Common Ruleset attached to API/WS ALB
resource "aws_wafv2_web_acl" "api_waf" {
  name        = "${var.project_slug}-${var.environment}-waf"
  scope       = "REGIONAL"
  description = "DDoS & Bot Protection for InkClash $1M Global UA Launch"

  default_action { allow {} }

  rule {
    name     = "RateLimitPerIp"
    priority = 1
    action { block {} }
    statement {
      rate_based_statement {
        limit              = 1500
        aggregate_key_type = "IP"
      }
    }
    visibility_config {
      cloudwatch_metrics_enabled = true
      metric_name                = "InkClashRateLimit"
      sampled_requests_enabled   = true
    }
  }

  rule {
    name     = "AWSManagedRulesCommonRuleSet"
    priority = 2
    override_action { none {} }
    statement {
      managed_rule_group_statement {
        name        = "AWSManagedRulesCommonRuleSet"
        vendor_name = "AWS"
      }
    }
    visibility_config {
      cloudwatch_metrics_enabled = true
      metric_name                = "InkClashCommonRules"
      sampled_requests_enabled   = true
    }
  }

  visibility_config {
    cloudwatch_metrics_enabled = true
    metric_name                = "InkClashApiWaf"
    sampled_requests_enabled   = true
  }
}

resource "aws_wafv2_web_acl_association" "alb_waf" {
  resource_arn = aws_lb.api_alb.arn
  web_acl_arn  = aws_wafv2_web_acl.api_waf.arn
}

# SNS Alerts for Ops & Push Notification Fan-Out (APNs brand_notify.caf + FCM brand_notify.wav)
resource "aws_sns_topic" "ops_alerts" {
  name = "${var.project_slug}-${var.environment}-ops-alerts"
}

resource "aws_sns_topic_subscription" "ops_email" {
  topic_arn = aws_sns_topic.ops_alerts.arn
  protocol  = "email"
  endpoint  = var.alarm_email
}

resource "aws_cloudwatch_metric_alarm" "alb_5xx_spike" {
  alarm_name          = "${var.project_slug}-${var.environment}-alb-5xx-spike"
  comparison_operator = "GreaterThanThreshold"
  evaluation_periods  = 2
  metric_name         = "HTTPCode_Target_5XX_Count"
  namespace           = "AWS/ApplicationELB"
  period              = 60
  statistic           = "Sum"
  threshold           = 15
  alarm_description   = "InkClash API 5xx error spike detected"
  alarm_actions       = [aws_sns_topic.ops_alerts.arn]
  dimensions = {
    LoadBalancer = aws_lb.api_alb.arn_suffix
  }
}
