# Отправка логов BPMSoft в VictoriaLogs

## Настройки на стороне приложения BPMSoft

1. Библиотеку **NLog.VictoriaLogs.BPMSoft.dll** положить в папку с приложением: ...\BPMSoft.WebApp\bin

2. Изменить файл *nlog.targets.config*:

	- В раздел **extensions** добавить: `<add assembly="NLog.VictoriaLogs.BPMSoft" />`
	
	- Добавить новую переменную, в которой указать путь сохранения логов для *VictoriaLogs*: `<variable name="LogVictoriaDir" value="C:/VictoriaLogs/${iis-site-name}/${iis-application-name}/Log" />`
	      
		> Переменная определяет директорию для сохранения логов в формате JSON, которые в дальнейшем будут считываться агентом сбора логов (Vector, vlogscli и т.д.) и отправляться в VictoriaLogs. Использование переменных *iis-site-name* и *iis-application-name* позволяет автоматически разделять логи разных IIS-сайтов и приложений.

	- В раздел **targets** добавить:

		```xml
        <target name="victoriaJson"
                xsi:type="File"
                archiveEvery="Day"
                archiveNumbering="Date"
                archiveDateFormat="yyyy_MM_dd"
                maxArchiveFiles="1" 
                fileName="${LogVictoriaDir}/VictoriaLogs.json">
          <layout xsi:type="JsonLayout">
            <attribute name="_time"
                       layout="${date:universalTime=true:o}" />
            <attribute name="_msg"
                       layout="${message}" />
            <attribute name="level"
                       layout="${level:upperCase=true}" />
            <attribute name="user"
                       layout="${UserName}" />
            <attribute name="host"
                       layout="${machinename}" />
            <attribute name="site"
                       layout="${iis-site-name}" /> 		
            <attribute name="threadid"
                       layout="${ThreadIdOrName}" />
            <attribute name="exception"
                       layout="${exception:format=tostring}" />
            <attribute name="logger" layout="${logger-map}" />
          </layout>
        </target>
		```

        | Поле       | Назначение |
        | ---------- |:----------:|
        | _time      | Время события в формате UTC ISO-8601. Используется VictoriaLogs как временная метка записи.     |
        | _msg       | Текст сообщения. Является основным содержимым лог-записи и отображается в интерфейсе VictoriaLogs.     |
        | level      | Уровень логирования (INFO, WARN, ERROR и т.д.). Используется для фильтрации и построения дашбордов.    |
        | user       | Текущий пользователь BPMSoft, выполнивший действие.     |
        | host       | Имя сервера, на котором был сформирован лог.     |
        | site       | Имя IIS-сайта.   |
        | threadid   | Имя или номер потока     |
        | exception  | Полный текст исключения, включая стек вызовов. Заполняется только для событий с ошибками.     |
        | logger     | Нормализованное имя логгера, полученное через NLog.VictoriaLogs.BPMSoft.dll. Используется для удобной группировки сообщений по компонентам системы.    |

3. Изменить файл *nlog.config*:

    - В раздел **rules** в самом начале добавить: `<logger name="*" minlevel="Info" writeTo="victoriaJson" />`

        > Правило записи в victoriaJson рекомендуется размещать первым в секции rules. NLog обрабатывает правила сверху вниз, и при наличии правил с параметром final="true" или более специфичных маршрутов часть событий может не попасть в VictoriaLogs.json. Размещение правила в начале гарантирует сбор всех логов, предназначенных для централизованного анализа в VictoriaLogs.

## Установка и настройка агента сбора логов Vector

1. Установить на целовом стенде Vector

2. Создать файл **vector.yaml**

    ```yml
    data_dir: "C:/VictoriaLogs/vector/data"

    sources:
      bpmsoft_logs:
        type: file

        include:
          - "C:/VictoriaLogs/iis-site-name/iis-application-name/Log/VictoriaLogs*.json"

        read_from: beginning

        ignore_older_secs: 172800

    transforms:
      parse_json:
        type: remap
        inputs:
          - bpmsoft_logs

        source: |
          . = parse_json!(string!(.message))

          .environment = "preprod"
          .application = "BPMSoft"

    sinks:
      victorialogs:
        type: elasticsearch

        inputs:
          - parse_json

        endpoints:
          - "http://ip:9428/insert/elasticsearch"

        mode: bulk

        api_version: v8

        compression: gzip

        healthcheck:
          enabled: false
    ```

    | Поле                               | Назначение |
    | ---------------------------------- |:----------:|
    | data_dir                           | Vector сохраняет в данном каталоге своё состояние: контрольные точки чтения файлов (checkpoints), метаданные и другую служебную информацию. После перезапуска продолжить чтение логов с последней обработанной позиции без потери данных и без повторной отправки уже обработанных записей.    |
    | sources                            | Определяет файлы для мониторинга. Маска позволяет автоматически обрабатывать как текущий лог-файл, так и архивные файлы, создаваемые NLog при ротации.     |
    | sources -> read_from               | При первом запуске агент начинает чтение с начала файла. Загрузка в VictoriaLogs уже существующих записей.    |
    | sources -> ignore_older_secs       | Файлы старше 2 суток (172800 секунд) будут игнорироваться.     |
    | . = parse_json!(string!(.message)) | Каждая строка файла читается как текст и преобразуется в JSON-объект. После выполнения операции все поля, сформированные NLog (_time, _msg, level, user, logger и другие), становятся отдельными полями события.     |

    > Дополнительно в каждую запись можно передавать пользовательские поля:
    > - environment - имя среды (preprod, prod и т.д.)
    > - application - название приложения.
      
    > VictoriaLogs поддерживает Elasticsearch Bulk API, поэтому используется sink типа elasticsearch.

## Настройка дашборда

Импортировать в VictoriaLogs дашборд из файла **VictoriaLogs.json**, который находится в папке dashboards проекта. 
Дашборд содержит готовые виджеты для анализа логов, включая фильтры по уровню логирования, пользователю, компоненту системы и времени события.

![image01.png](https://github.com/codepapery/NLog.VictoriaLogs.BPMSoft/blob/master/dashboards/image01.png)
