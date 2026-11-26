CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;
DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    ALTER DATABASE CHARACTER SET utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `material_categories` (
        `id` int NOT NULL AUTO_INCREMENT,
        `category_name` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
        `description` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_material_categories` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `suppliers` (
        `id` int NOT NULL AUTO_INCREMENT,
        `supplier_name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `contact_person` varchar(150) CHARACTER SET utf8mb4 NULL,
        `phone` varchar(30) CHARACTER SET utf8mb4 NULL,
        `email` varchar(200) CHARACTER SET utf8mb4 NULL,
        `location` varchar(200) CHARACTER SET utf8mb4 NULL,
        `materials_supplied` varchar(500) CHARACTER SET utf8mb4 NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_suppliers` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `users` (
        `id` int NOT NULL AUTO_INCREMENT,
        `full_name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `username` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `email` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
        `password` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
        `role` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
        `phone` varchar(30) CHARACTER SET utf8mb4 NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_users` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `worker_types` (
        `id` int NOT NULL AUTO_INCREMENT,
        `type_name` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
        `default_daily_rate` decimal(15,2) NOT NULL,
        `description` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_worker_types` PRIMARY KEY (`id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `materials` (
        `id` int NOT NULL AUTO_INCREMENT,
        `category_id` int NOT NULL,
        `material_name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `unit` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
        `current_price` decimal(15,2) NOT NULL,
        `description` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_materials` PRIMARY KEY (`id`),
        CONSTRAINT `FK_materials_material_categories_category_id` FOREIGN KEY (`category_id`) REFERENCES `material_categories` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `audit_logs` (
        `id` int NOT NULL AUTO_INCREMENT,
        `actor_user_id` int NULL,
        `action` varchar(80) CHARACTER SET utf8mb4 NOT NULL,
        `entity_name` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `entity_id` int NULL,
        `summary` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
        `created_at` datetime(6) NOT NULL,
        CONSTRAINT `PK_audit_logs` PRIMARY KEY (`id`),
        CONSTRAINT `FK_audit_logs_users_actor_user_id` FOREIGN KEY (`actor_user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `notification_logs` (
        `id` int NOT NULL AUTO_INCREMENT,
        `user_id` int NOT NULL,
        `event_type` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `message` longtext CHARACTER SET utf8mb4 NOT NULL,
        `channel` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `is_read` tinyint(1) NOT NULL,
        `created_at` datetime(6) NOT NULL,
        CONSTRAINT `PK_notification_logs` PRIMARY KEY (`id`),
        CONSTRAINT `FK_notification_logs_users_user_id` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `otp_verifications` (
        `id` int NOT NULL AUTO_INCREMENT,
        `user_id` int NOT NULL,
        `otp_code` varchar(10) CHARACTER SET utf8mb4 NOT NULL,
        `expires_at` datetime(6) NOT NULL,
        `is_used` tinyint(1) NOT NULL,
        `created_at` datetime(6) NOT NULL,
        CONSTRAINT `PK_otp_verifications` PRIMARY KEY (`id`),
        CONSTRAINT `FK_otp_verifications_users_user_id` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `projects` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `location` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `description` varchar(2000) CHARACTER SET utf8mb4 NULL,
        `start_date` datetime(6) NOT NULL,
        `expected_end_date` datetime(6) NOT NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `budget` decimal(15,2) NULL,
        `created_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_projects` PRIMARY KEY (`id`),
        CONSTRAINT `FK_projects_users_created_by` FOREIGN KEY (`created_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `user_permissions` (
        `id` int NOT NULL AUTO_INCREMENT,
        `user_id` int NOT NULL,
        `permission_key` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `is_granted` tinyint(1) NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_user_permissions` PRIMARY KEY (`id`),
        CONSTRAINT `FK_user_permissions_users_user_id` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `site_workers` (
        `id` int NOT NULL AUTO_INCREMENT,
        `worker_type_id` int NOT NULL,
        `full_name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `phone` varchar(30) CHARACTER SET utf8mb4 NULL,
        `daily_rate` decimal(15,2) NOT NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_site_workers` PRIMARY KEY (`id`),
        CONSTRAINT `FK_site_workers_worker_types_worker_type_id` FOREIGN KEY (`worker_type_id`) REFERENCES `worker_types` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `daily_site_reports` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `report_date` datetime(6) NOT NULL,
        `work_completed` varchar(3000) CHARACTER SET utf8mb4 NOT NULL,
        `workers_present_count` int NOT NULL,
        `materials_consumed_summary` varchar(2000) CHARACTER SET utf8mb4 NULL,
        `challenges_encountered` varchar(2000) CHARACTER SET utf8mb4 NULL,
        `planned_next_day_work` varchar(2000) CHARACTER SET utf8mb4 NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_daily_site_reports` PRIMARY KEY (`id`),
        CONSTRAINT `FK_daily_site_reports_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_daily_site_reports_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `material_purchases` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `material_id` int NOT NULL,
        `supplier_id` int NULL,
        `supplier_name` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `quantity` decimal(15,2) NOT NULL,
        `unit_price` decimal(15,2) NOT NULL,
        `total_price` decimal(15,2) NOT NULL,
        `purchase_date` datetime(6) NOT NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_material_purchases` PRIMARY KEY (`id`),
        CONSTRAINT `FK_material_purchases_materials_material_id` FOREIGN KEY (`material_id`) REFERENCES `materials` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_purchases_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_purchases_suppliers_supplier_id` FOREIGN KEY (`supplier_id`) REFERENCES `suppliers` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_purchases_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `material_stock_movements` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `material_id` int NOT NULL,
        `movement_type` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `quantity` decimal(15,2) NOT NULL,
        `unit_price` decimal(15,2) NOT NULL,
        `total_price` decimal(15,2) NOT NULL,
        `movement_date` datetime(6) NOT NULL,
        `description` varchar(500) CHARACTER SET utf8mb4 NULL,
        `reference_type` varchar(50) CHARACTER SET utf8mb4 NULL,
        `reference_id` int NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        CONSTRAINT `PK_material_stock_movements` PRIMARY KEY (`id`),
        CONSTRAINT `FK_material_stock_movements_materials_material_id` FOREIGN KEY (`material_id`) REFERENCES `materials` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_stock_movements_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_stock_movements_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `material_transfers` (
        `id` int NOT NULL AUTO_INCREMENT,
        `source_project_id` int NOT NULL,
        `destination_project_id` int NOT NULL,
        `material_id` int NOT NULL,
        `quantity` decimal(15,2) NOT NULL,
        `unit_price_snapshot` decimal(15,2) NOT NULL,
        `transfer_date` datetime(6) NOT NULL,
        `notes` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_material_transfers` PRIMARY KEY (`id`),
        CONSTRAINT `FK_material_transfers_materials_material_id` FOREIGN KEY (`material_id`) REFERENCES `materials` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_transfers_projects_destination_project_id` FOREIGN KEY (`destination_project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_transfers_projects_source_project_id` FOREIGN KEY (`source_project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_transfers_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `material_usage` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `material_id` int NOT NULL,
        `quantity_used` decimal(15,2) NOT NULL,
        `unit_price` decimal(15,2) NOT NULL,
        `total_cost` decimal(15,2) NOT NULL,
        `usage_date` datetime(6) NOT NULL,
        `activity_description` varchar(1000) CHARACTER SET utf8mb4 NOT NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_material_usage` PRIMARY KEY (`id`),
        CONSTRAINT `FK_material_usage_materials_material_id` FOREIGN KEY (`material_id`) REFERENCES `materials` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_usage_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_usage_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `material_wastages` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `material_id` int NOT NULL,
        `quantity_wasted` decimal(15,2) NOT NULL,
        `reason` varchar(1000) CHARACTER SET utf8mb4 NOT NULL,
        `wastage_date` datetime(6) NOT NULL,
        `evidence_file_path` varchar(500) CHARACTER SET utf8mb4 NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_material_wastages` PRIMARY KEY (`id`),
        CONSTRAINT `FK_material_wastages_materials_material_id` FOREIGN KEY (`material_id`) REFERENCES `materials` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_wastages_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_material_wastages_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `project_activities` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `activity_title` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `activity_description` varchar(2000) CHARACTER SET utf8mb4 NULL,
        `activity_date` datetime(6) NOT NULL,
        `progress_percentage` int NOT NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_project_activities` PRIMARY KEY (`id`),
        CONSTRAINT `CK_project_activities_progress` CHECK (progress_percentage >= 0 AND progress_percentage <= 100),
        CONSTRAINT `FK_project_activities_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_project_activities_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `project_managers` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `user_id` int NOT NULL,
        `assigned_date` datetime(6) NOT NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_project_managers` PRIMARY KEY (`id`),
        CONSTRAINT `FK_project_managers_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_project_managers_users_user_id` FOREIGN KEY (`user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `project_material_stock` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `material_id` int NOT NULL,
        `quantity_available` decimal(15,2) NOT NULL,
        `minimum_quantity` decimal(15,2) NOT NULL,
        `average_unit_price` decimal(15,2) NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_project_material_stock` PRIMARY KEY (`id`),
        CONSTRAINT `FK_project_material_stock_materials_material_id` FOREIGN KEY (`material_id`) REFERENCES `materials` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_project_material_stock_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `project_tasks` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `assigned_to_user_id` int NULL,
        `title` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
        `description` varchar(2000) CHARACTER SET utf8mb4 NULL,
        `priority` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
        `start_date` datetime(6) NOT NULL,
        `due_date` datetime(6) NOT NULL,
        `status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `completion_percentage` int NOT NULL,
        `created_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_project_tasks` PRIMARY KEY (`id`),
        CONSTRAINT `CK_project_tasks_completion` CHECK (completion_percentage >= 0 AND completion_percentage <= 100),
        CONSTRAINT `FK_project_tasks_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_project_tasks_users_assigned_to_user_id` FOREIGN KEY (`assigned_to_user_id`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_project_tasks_users_created_by` FOREIGN KEY (`created_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `scheduled_report_snapshots` (
        `id` int NOT NULL AUTO_INCREMENT,
        `report_type` varchar(80) CHARACTER SET utf8mb4 NOT NULL,
        `project_id` int NULL,
        `period_start` datetime(6) NOT NULL,
        `period_end` datetime(6) NOT NULL,
        `format` varchar(20) CHARACTER SET utf8mb4 NOT NULL,
        `file_path` varchar(500) CHARACTER SET utf8mb4 NULL,
        `summary_text` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `generated_at` datetime(6) NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_scheduled_report_snapshots` PRIMARY KEY (`id`),
        CONSTRAINT `FK_scheduled_report_snapshots_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `worker_attendance` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `worker_id` int NOT NULL,
        `work_date` datetime(6) NOT NULL,
        `attendance_status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `work_description` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `recorded_by` int NOT NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_worker_attendance` PRIMARY KEY (`id`),
        CONSTRAINT `FK_worker_attendance_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_worker_attendance_site_workers_worker_id` FOREIGN KEY (`worker_id`) REFERENCES `site_workers` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_worker_attendance_users_recorded_by` FOREIGN KEY (`recorded_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `daily_site_report_photos` (
        `id` int NOT NULL AUTO_INCREMENT,
        `daily_site_report_id` int NOT NULL,
        `file_path` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
        `caption` varchar(250) CHARACTER SET utf8mb4 NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_daily_site_report_photos` PRIMARY KEY (`id`),
        CONSTRAINT `FK_daily_site_report_photos_daily_site_reports_daily_site_repor~` FOREIGN KEY (`daily_site_report_id`) REFERENCES `daily_site_reports` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE TABLE `worker_payments` (
        `id` int NOT NULL AUTO_INCREMENT,
        `project_id` int NOT NULL,
        `worker_id` int NOT NULL,
        `attendance_id` int NOT NULL,
        `work_date` datetime(6) NOT NULL,
        `daily_rate` decimal(15,2) NOT NULL,
        `amount_owed` decimal(15,2) NOT NULL,
        `amount_paid` decimal(15,2) NOT NULL,
        `payment_status` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
        `paid_by` int NULL,
        `notes` varchar(1000) CHARACTER SET utf8mb4 NULL,
        `created_at` datetime(6) NOT NULL,
        `updated_at` datetime(6) NOT NULL,
        `is_deleted` tinyint(1) NOT NULL,
        `deleted_at` datetime(6) NULL,
        `deleted_by` int NULL,
        CONSTRAINT `PK_worker_payments` PRIMARY KEY (`id`),
        CONSTRAINT `FK_worker_payments_projects_project_id` FOREIGN KEY (`project_id`) REFERENCES `projects` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_worker_payments_site_workers_worker_id` FOREIGN KEY (`worker_id`) REFERENCES `site_workers` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_worker_payments_users_paid_by` FOREIGN KEY (`paid_by`) REFERENCES `users` (`id`) ON DELETE RESTRICT,
        CONSTRAINT `FK_worker_payments_worker_attendance_attendance_id` FOREIGN KEY (`attendance_id`) REFERENCES `worker_attendance` (`id`) ON DELETE RESTRICT
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_audit_logs_actor_user_id` ON `audit_logs` (`actor_user_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_daily_site_report_photos_daily_site_report_id` ON `daily_site_report_photos` (`daily_site_report_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_daily_site_reports_project_id` ON `daily_site_reports` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_daily_site_reports_recorded_by` ON `daily_site_reports` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_purchases_material_id` ON `material_purchases` (`material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_purchases_project_id` ON `material_purchases` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_purchases_recorded_by` ON `material_purchases` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_purchases_supplier_id` ON `material_purchases` (`supplier_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_stock_movements_material_id` ON `material_stock_movements` (`material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_stock_movements_project_id` ON `material_stock_movements` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_stock_movements_recorded_by` ON `material_stock_movements` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_transfers_destination_project_id` ON `material_transfers` (`destination_project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_transfers_material_id` ON `material_transfers` (`material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_transfers_recorded_by` ON `material_transfers` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_transfers_source_project_id` ON `material_transfers` (`source_project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_usage_material_id` ON `material_usage` (`material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_usage_project_id` ON `material_usage` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_usage_recorded_by` ON `material_usage` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_wastages_material_id` ON `material_wastages` (`material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_wastages_project_id` ON `material_wastages` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_material_wastages_recorded_by` ON `material_wastages` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_materials_category_id` ON `materials` (`category_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_notification_logs_user_id` ON `notification_logs` (`user_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_otp_verifications_user_id` ON `otp_verifications` (`user_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_activities_project_id` ON `project_activities` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_activities_recorded_by` ON `project_activities` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_project_managers_project_id_user_id` ON `project_managers` (`project_id`, `user_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_managers_user_id` ON `project_managers` (`user_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_material_stock_material_id` ON `project_material_stock` (`material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_project_material_stock_project_id_material_id` ON `project_material_stock` (`project_id`, `material_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_tasks_assigned_to_user_id` ON `project_tasks` (`assigned_to_user_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_tasks_created_by` ON `project_tasks` (`created_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_project_tasks_project_id` ON `project_tasks` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_projects_created_by` ON `projects` (`created_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_scheduled_report_snapshots_project_id` ON `scheduled_report_snapshots` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_site_workers_worker_type_id` ON `site_workers` (`worker_type_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_user_permissions_user_id_permission_key` ON `user_permissions` (`user_id`, `permission_key`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_users_email` ON `users` (`email`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_users_username` ON `users` (`username`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_worker_attendance_project_id_worker_id_work_date` ON `worker_attendance` (`project_id`, `worker_id`, `work_date`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_worker_attendance_recorded_by` ON `worker_attendance` (`recorded_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_worker_attendance_worker_id` ON `worker_attendance` (`worker_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_worker_payments_attendance_id` ON `worker_payments` (`attendance_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_worker_payments_paid_by` ON `worker_payments` (`paid_by`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_worker_payments_project_id` ON `worker_payments` (`project_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    CREATE INDEX `IX_worker_payments_worker_id` ON `worker_payments` (`worker_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261126132405_InitialCreate') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261126132405_InitialCreate', '9.0.0');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

