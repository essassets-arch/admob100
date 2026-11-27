resource "aws_s3_bucket" "liveops" {
  bucket_prefix = "${var.project_name}-${var.environment}-liveops-"
}

resource "aws_s3_bucket_versioning" "liveops" {
  bucket = aws_s3_bucket.liveops.id
  versioning_configuration { status = "Enabled" }
}

resource "aws_s3_bucket_public_access_block" "liveops" {
  bucket                  = aws_s3_bucket.liveops.id
  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

resource "aws_cloudfront_origin_access_control" "liveops" {
  name                              = "${var.project_name}-${var.environment}-oac"
  origin_access_control_origin_type = "s3"
  signing_behavior                  = "always"
  signing_protocol                  = "sigv4"
}

resource "aws_cloudfront_distribution" "liveops" {
  enabled             = true
  default_root_object = "index.html"

  origin {
    domain_name              = aws_s3_bucket.liveops.bucket_regional_domain_name
    origin_id                = "s3-liveops"
    origin_access_control_id = aws_cloudfront_origin_access_control.liveops.id
  }

  default_cache_behavior {
    target_origin_id       = "s3-liveops"
    viewer_protocol_policy = "redirect-to-https"
    allowed_methods        = ["GET", "HEAD", "OPTIONS"]
    cached_methods         = ["GET", "HEAD"]
    compress               = true
    forwarded_values {
      query_string = false
      cookies { forward = "none" }
    }
  }

  restrictions {
    geo_restriction { restriction_type = "none" }
  }

  viewer_certificate {
    cloudfront_default_certificate = true
  }
}

resource "aws_s3_bucket_policy" "liveops_oac" {
  bucket = aws_s3_bucket.liveops.id
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Sid       = "AllowCloudFrontOACReadOnly"
      Effect    = "Allow"
      Principal = { Service = "cloudfront.amazonaws.com" }
      Action    = "s3:GetObject"
      Resource  = "${aws_s3_bucket.liveops.arn}/*"
      Condition = {
        StringEquals = {
          "AWS:SourceArn" = aws_cloudfront_distribution.liveops.arn
        }
      }
    }]
  })
}
