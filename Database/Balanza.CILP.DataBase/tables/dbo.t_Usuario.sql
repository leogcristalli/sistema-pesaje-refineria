CREATE TABLE [t_Usuario] (
     [Id_Usuario]			INT IDENTITY(1,1)	NOT NULL
    ,[IdRed_Usuario]		VARCHAR(50)			NOT NULL
    ,[Nombre_Usuario]		VARCHAR(100)		NOT NULL
    ,[Apellido_Usuario]		VARCHAR(100)		NOT NULL
    ,[NroDocumento_Usuario] VARCHAR(12)			NOT NULL
    ,[PasswordHash_Usuario] VARCHAR(255)		NOT NULL
    ,[Id_TipoDocumento]		TINYINT				NOT NULL
    ,[Activo_Usuario]		BIT	DEFAULT(1)		NOT NULL
    ,[TotpSecreto_Usuario]		VARCHAR(255)		NULL			-- secreto TOTP cifrado (doble factor)
    ,[TotpHabilitado_Usuario]	BIT	DEFAULT(0)		NOT NULL	-- 1 = el usuario confirmó su autenticador
    ,[TotpUltimoPaso_Usuario]	BIGINT				NULL			-- último paso de tiempo aceptado (evita reutilizar un código)
	,[Audit_insert_date]	DATETIME			DEFAULT(dbo.fn_AhoraBuenosAires()) NOT NULL
	,[Audit_insert_user]	VARCHAR(50)			DEFAULT(dbo.fn_getcurrentuser()) NOT NULL
	,[Audit_update_date]	DATETIME			NULL
	,[Audit_update_user]	VARCHAR(50)			NULL
	,CONSTRAINT [PK_Usuario] PRIMARY KEY CLUSTERED (id_usuario ASC)
	,CONSTRAINT [FK_Usuario_TipoDocumentoIdentidad] FOREIGN KEY([Id_TipoDocumento]) REFERENCES [t_TipoDocumentoIdentidad]([Id_TipoDocumentoIdentidad])
)
GO;

-- El ID de red es el nombre de usuario del login: no puede repetirse (tampoco con un usuario dado de baja).
CREATE UNIQUE NONCLUSTERED INDEX [UX_Usuario_IdRed]
	ON [dbo].[t_Usuario] ([IdRed_Usuario]);
GO
--
CREATE TRIGGER tg_usuario_u
ON [dbo].[t_usuario]
FOR UPDATE AS
	--
	SET NOCOUNT ON;
	--
	UPDATE	t
	SET 
			 audit_update_user = dbo.fn_getcurrentuser()
			,audit_update_date = dbo.fn_AhoraBuenosAires()
	FROM	dbo.t_usuario t
	INNER JOIN INSERTED AS i ON (i.id_usuario = t.id_usuario)
	--
GO;