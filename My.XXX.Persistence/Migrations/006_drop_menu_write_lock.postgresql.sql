-- 部署前停止仍依赖菜单锁表的旧版 API 实例。
DROP TABLE IF EXISTS public."MenuWriteLock";
