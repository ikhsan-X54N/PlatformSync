SELECT
    p.UniqueName AS PlatformName,
    p.Id         AS Id,
    w.Id         AS PlatformId,
    w.UniqueName AS UniqueName,
    w.Latitude,
    w.Longitude,
    w.CreatedAt,
    w.UpdatedAt
FROM Platform p
JOIN (
    SELECT *,
           ROW_NUMBER() OVER (PARTITION BY PlatformId ORDER BY UpdatedAt DESC) AS rn
    FROM Well
) w ON w.PlatformId = p.Id
WHERE w.rn = 1
ORDER BY p.UniqueName;